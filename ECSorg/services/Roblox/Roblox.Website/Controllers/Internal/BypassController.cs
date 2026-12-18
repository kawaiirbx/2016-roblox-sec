using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Web;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Net.Http.Headers;
using Roblox.Dto.Persistence;
using Roblox.Dto.Users;
using MVC = Microsoft.AspNetCore.Mvc;
using Roblox.Libraries.Assets;
using Roblox.Libraries.FastFlag;
using Roblox.Libraries.RobloxApi;
using Roblox.Logging;
using Roblox.Services.Exceptions;
using BadRequestException = Roblox.Exceptions.BadRequestException;
using Roblox.Models.Assets;
using Roblox.Models.GameServer;
using Roblox.Models.Users;
using Roblox.Services;
using Roblox.Services.App.FeatureFlags;
using Roblox.Website.Filters;
using Roblox.Website.Middleware;
using Roblox.Website.WebsiteModels.Asset;
using Roblox.Website.WebsiteModels.Games;
using HttpGet = Roblox.Website.Controllers.HttpGetBypassAttribute;
using MultiGetEntry = Roblox.Dto.Assets.MultiGetEntry;
using SameSiteMode = Microsoft.AspNetCore.Http.SameSiteMode;
using ServiceProvider = Roblox.Services.ServiceProvider;
using Type = Roblox.Models.Assets.Type;

namespace Roblox.Website.Controllers
{
    [MVC.ApiController]
    [MVC.Route("/")]
    public class BypassController : ControllerBase
    {
        private sealed record StudioAuthTicket(string sessionCookie, string sessionId, DateTimeOffset expiresAt);
        private static readonly ConcurrentDictionary<string, StudioAuthTicket> studioAuthTickets = new();

        [HttpGet("internal/release-metadata")]
        public dynamic GetReleaseMetaData([Required] string requester)
        {
            throw new RobloxException(RobloxException.BadRequest, 0, "BadRequest");
        }

        [HttpGet("asset/shader")]
        public async Task<MVC.FileResult> GetShaderAsset(long id)
        {
            var isMaterialOrShader = BypassControllerMetadata.materialAndShaderAssetIds.Contains(id);
            if (!isMaterialOrShader)
            {
                // Would redirect but that could lead to infinite loop.
                // Just throw instead
                throw new RobloxException(400, 0, "BadRequest");
            }

            var assetId = id;
            try
            {
                var ourId = await services.assets.GetAssetIdFromRobloxAssetId(assetId);
                assetId = ourId;
            }
            catch (RecordNotFoundException)
            {
                // Doesn't exist yet, so create it
                var migrationResult = await MigrateItem.MigrateItemFromRoblox(assetId.ToString(), false, null, default, new ProductDataResponse()
                {
                    Name = "ShaderConversion" + id,
                    AssetTypeId = Type.Special, // Image
                    Created = DateTime.UtcNow,
                    Updated = DateTime.UtcNow,
                    Description = "ShaderConversion1.0",
                });
                assetId = migrationResult.assetId;
            }
            
            var latestVersion = await services.assets.GetLatestAssetVersion(assetId);
            if (latestVersion.contentUrl is null)
            {
                throw new RobloxException(403, 0, "Forbidden"); // ?
            }
            // These files are large, encourage clients to cache them
            HttpContext.Response.Headers.CacheControl = new CacheControlHeaderValue()
            {
                Public = true,
                MaxAge = TimeSpan.FromDays(360),
            }.ToString();
            var assetContent = await services.assets.GetAssetContent(latestVersion.contentUrl);
            return File(assetContent, "application/binary");
        }

        private bool IsRcc()
        {
            var rccAccessKey = Request.Headers.ContainsKey("accessKey") ? Request.Headers["accessKey"].ToString() : null;
            var isRcc = rccAccessKey == Configuration.RccAuthorization;
            return isRcc;
        }

        [HttpGet("asset")]
        public async Task<MVC.ActionResult> GetAssetById(long id, Type? assetTypeId = null)
        {
            if (assetTypeId is not null && assetTypeId is not Type.Image and not Type.Mesh)
                throw new BadRequestException();

            // TODO: This endpoint needs to be updated to return a URL to the asset, not the asset itself.
            // The reason for this is so that cloudflare can cache assets without caching the response of this endpoint, which might be different depending on the client making the request (e.g. under 18 user, over 18 user, rcc, etc).
            var is18OrOver = false;
            if (userSession != null)
            {
                is18OrOver = await services.users.Is18Plus(userSession.userId);
            }

            // TEMPORARY UNTIL AUTH WORKS ON STUDIO! REMEMBER TO REMOVE
            if (HttpContext.Request.Headers.ContainsKey("RbxTempBypassFor18PlusAssets"))
            {
                is18OrOver = true;
            }
            
            var assetId = id;
            var invalidIdKey = "InvalidAssetIdForConversionV1:" + assetId;
            // Opt
            if (Services.Cache.distributed.StringGetMemory(invalidIdKey) != null)
                throw new RobloxException(400, 0, "Asset is invalid or does not exist");
            
            var isBotRequest = Request.Headers["bot-auth"].ToString() == Roblox.Configuration.BotAuthorization;
            var isLoggedIn = userSession != null;
            var encryptionEnabled = !isBotRequest; // bots can't handle encryption :(
#if DEBUG == false
            var userAgent = Request.Headers["User-Agent"].FirstOrDefault()?.ToLower();
            var requester = Request.Headers["Requester"].FirstOrDefault()?.ToLower();
            if (!isBotRequest && !isLoggedIn) {
                if (userAgent is null) throw new BadRequestException();
                if (requester is null) throw new BadRequestException();
                // Client = studio/client, Server = rcc
                if (requester != "client" && requester != "server")
                {
                    throw new BadRequestException();
                }

                if (!BypassControllerMetadata.allowedUserAgents.Contains(userAgent))
                {
                    throw new BadRequestException();
                }
            }
#endif

            var isMaterialOrShader = BypassControllerMetadata.materialAndShaderAssetIds.Contains(assetId);
            if (isMaterialOrShader)
            {
                return new MVC.RedirectResult("/asset/shader?id=" + assetId);
            }

            var isRcc = IsRcc();
            if (isRcc)
                encryptionEnabled = false;
#if DEBUG
            encryptionEnabled = false;
#endif
            MultiGetEntry details;
            try 
            {
                details = await services.assets.GetAssetCatalogInfo(assetId);
            } 
            catch (RecordNotFoundException) 
            {
                try
                {
                    var ourId = await services.assets.GetAssetIdFromRobloxAssetId(assetId);
                    assetId = ourId;
                }
                catch (RecordNotFoundException)
                {
                    if (await Services.Cache.distributed.StringGetAsync(invalidIdKey) != null)
                        throw new RobloxException(400, 0, "Asset is invalid or does not exist");
                    
                    try
                    {
                        // Doesn't exist yet, so create it
                        var allowedTypes = assetTypeId is { } hintedType
                            ? new[] { hintedType }
                            : new[]
                            {
                                Type.Image,
                                Type.Audio,
                                Type.Mesh,
                                Type.Lua,
                                Type.Model,
                                Type.Decal,
                                Type.Animation,
                                Type.SolidModel,
                                Type.MeshPart,
                                Type.ClimbAnimation,
                                Type.DeathAnimation,
                                Type.FallAnimation,
                                Type.IdleAnimation,
                                Type.JumpAnimation,
                                Type.RunAnimation,
                                Type.SwimAnimation,
                                Type.WalkAnimation,
                                Type.PoseAnimation,
                            };
                        ProductDataResponse? defaultResponse = assetTypeId is { } typeHint
                            ? new ProductDataResponse
                            {
                                AssetTypeId = typeHint,
                                Name = $"Asset{assetId}",
                                Description = "Renderer dependency",
                                Created = DateTime.UtcNow,
                                Updated = DateTime.UtcNow,
                            }
                            : null;
                        var migrationResult = await MigrateItem.MigrateItemFromRoblox(assetId.ToString(), false, null,
                            allowedTypes, defaultResponse, doRender: false);
                        assetId = migrationResult.assetId;
                    }
                    catch (AssetTypeNotAllowedException)
                    {
                        // TODO: permanently insert as invalid for AssetTypeNotAllowedException in a table
                        await Services.Cache.distributed.StringSetAsync(invalidIdKey,
                            "{}", TimeSpan.FromDays(7));
                        throw new RobloxException(400, 0, "Asset is invalid or does not exist");
                    }
                    catch (Exception e)
                    {
                        Writer.Info(LogGroup.AssetDelivery, "Failed to migrate asset " + assetId + " - " + e.Message + "\n" + e.StackTrace);
                        var isTransientFailure =
                            e is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } ||
                            e is OperationCanceledException;
                        if (!isTransientFailure)
                        {
                            await Services.Cache.distributed.StringSetAsync(invalidIdKey,
                                "{}", TimeSpan.FromMinutes(1));
                            throw new RobloxException(400, 0, "Asset is invalid or does not exist");
                        }

                        throw new RobloxException(503, 0, "Asset delivery is temporarily unavailable");
                    }
                }
                details = await services.assets.GetAssetCatalogInfo(assetId);
            }
            if (details.is18Plus && !isRcc && !isBotRequest && !is18OrOver)
                throw new RobloxException(400, 0, "AssetTemporarilyUnavailable");
                // details.moderationStatus != ModerationStatus.ReviewApproved (removing the thing where your asset has to be approved)
            //if (!isRcc && !isBotRequest)
            //    throw new RobloxException(403, 0, "Asset not approved for requester");
            
            var latestVersion = await services.assets.GetLatestAssetVersion(assetId);
            Stream? assetContent = null;
            switch (details.assetType)
            {
                // Special types
                case Roblox.Models.Assets.Type.TeeShirt:
                    return new MVC.FileContentResult(Encoding.UTF8.GetBytes(ContentFormatters.GetTeeShirt(latestVersion.contentId)), "application/binary");
                case Models.Assets.Type.Shirt:
                    return new MVC.FileContentResult(Encoding.UTF8.GetBytes(ContentFormatters.GetShirt(latestVersion.contentId)), "application/binary");
                case Models.Assets.Type.Pants:
                    return new MVC.FileContentResult(Encoding.UTF8.GetBytes(ContentFormatters.GetPants(latestVersion.contentId)), "application/binary");
                // Types that require no authentication and aren't encrypted
                case Models.Assets.Type.Image:
                case Models.Assets.Type.Special:
                    if (latestVersion.contentUrl != null)
                        assetContent = await services.assets.GetAssetContent(latestVersion.contentUrl);
                    // encryptionEnabled = false;
                    break;
                // Types that require no authentication
                case Models.Assets.Type.Audio:
                case Models.Assets.Type.Mesh:
                case Models.Assets.Type.Hat:
                case Models.Assets.Type.Model:
                case Models.Assets.Type.Decal:
                case Models.Assets.Type.Head:
                case Models.Assets.Type.Face:
                case Models.Assets.Type.Gear:
                case Models.Assets.Type.Badge:
                case Models.Assets.Type.Animation:
                case Models.Assets.Type.Torso:
                case Models.Assets.Type.RightArm:
                case Models.Assets.Type.LeftArm:
                case Models.Assets.Type.RightLeg:
                case Models.Assets.Type.LeftLeg:
                case Models.Assets.Type.Package:
                case Models.Assets.Type.GamePass:
                case Models.Assets.Type.Plugin: // TODO: do plugins need auth?
                case Models.Assets.Type.MeshPart:
                case Models.Assets.Type.HairAccessory:
                case Models.Assets.Type.FaceAccessory:
                case Models.Assets.Type.NeckAccessory:
                case Models.Assets.Type.ShoulderAccessory:
                case Models.Assets.Type.FrontAccessory:
                case Models.Assets.Type.BackAccessory:
                case Models.Assets.Type.WaistAccessory:
                case Models.Assets.Type.ClimbAnimation:
                case Models.Assets.Type.DeathAnimation:
                case Models.Assets.Type.FallAnimation:
                case Models.Assets.Type.IdleAnimation:
                case Models.Assets.Type.JumpAnimation:
                case Models.Assets.Type.RunAnimation:
                case Models.Assets.Type.SwimAnimation:
                case Models.Assets.Type.WalkAnimation:
                case Models.Assets.Type.PoseAnimation:
                case Models.Assets.Type.SolidModel:
                    if (latestVersion.contentUrl is null)
                        throw new RobloxException(400, 0, "BadRequest"); // todo: should we log this?
                    if (details.assetType == Models.Assets.Type.Audio)
                    {
                        // Convert to WAV file since that's what web client requires
                        assetContent = await services.assets.GetAudioContentAsWav(assetId, latestVersion.contentUrl);
                    }
                    else
                    {
                        assetContent = await services.assets.GetAssetContent(latestVersion.contentUrl);
                    }
                    break;
                default:
                    // anything else requires auth
                    var ok = false;
                    if (isRcc)
                    {
                        encryptionEnabled = false;
                        var placeIdHeader = Request.Headers["roblox-place-id"].ToString();
                        long placeId = 0;
                        if (!string.IsNullOrEmpty(placeIdHeader))
                        {
                            try
                            {
                                placeId = long.Parse(Request.Headers["roblox-place-id"].ToString());
                            }
                            catch (FormatException)
                            {
                                // Ignore
                            }
                        }
                        // if rcc is trying to access current place, allow through
                        ok = (placeId == assetId);
                        // If game server is trying to load a new place (current placeId is empty), then allow it
                        if (!ok && details.assetType == Models.Assets.Type.Place && placeId == 0)
                        {
                            // Game server is trying to load, so allow it
                            ok = true;
                        }
                        // If rcc is making the request, but it's not for a place, validate the request:
                        if (!ok)
                        {
                            // Check permissions
                            var placeDetails = await services.assets.GetAssetCatalogInfo(placeId);
                            if (placeDetails.creatorType == details.creatorType &&
                                placeDetails.creatorTargetId == details.creatorTargetId)
                            {
                                // We are authorized
                                ok = true;
                            }
                        }
                    }
                    else
                    {
                        // It's not RCC making the request. are we authorized?
                        if (userSession != null)
                        {
                            // Use current user as access check
                            ok = await services.assets.CanUserModifyItem(assetId, userSession.userId);
                            if (!ok)
                            {
                                // Note that all users have access to "Roblox"'s content for legacy reasons
                                ok = (details.creatorType == CreatorType.User && details.creatorTargetId == 1);
                            }
#if DEBUG
                            // If staff, allow access in debug builds
                            if (await services.users.IsUserStaff(userSession.userId))
                            {
                                ok = true;
                            }
#endif
                            // Don't encrypt assets being sent to authorized users - they could be trying to download their own place to give to a friend or something
                            if (ok)
                            {
                                encryptionEnabled = false;
                            }
                        }
                    }

                    if (latestVersion.contentUrl != null)
                    {
                        assetContent = await services.assets.GetAssetContent(latestVersion.contentUrl);
                    }

                    break;
            }

            if (assetContent != null)
            {
                return File(assetContent, "application/binary");
            }

            Console.WriteLine("[info] got BadRequest on /asset/ endpoint");
            throw new BadRequestException();
        }

        [HttpGet("Game/GamePass/GamePassHandler.ashx")]
        public async Task<string> GamePassHandler(string Action, long UserID, long PassID)
        {
            if (Action == "HasPass")
            {
                var has = await services.users.GetUserAssets(UserID, PassID);
                return has.Any() ? "True" : "False";
            }

            throw new NotImplementedException();
        }

        [HttpGet("Game/LuaWebService/HandleSocialRequest.ashx")]
        public async Task<string> LuaSocialRequest([Required, MVC.FromQuery] string method, long? playerid = null, long? groupid = null, long? userid = null)
        {
            // TODO: Implement these
            method = method.ToLower();
            if (method == "isingroup" && playerid != null && groupid != null)
            {
                bool isInGroup = false;
                try
                {
                    var group = await services.groups.GetUserRoleInGroup((long) groupid, (long) playerid);
                    if (group.rank != 0)
                        isInGroup = true;
                }
                catch (Exception)
                {
                    
                }

                return "<Value Type=\"boolean\">"+(isInGroup ? "true" : "false")+"</Value>";
            }

            if (method == "getgrouprank" && playerid != null && groupid != null)
            {
                int rank = 0;
                try
                {
                    var group = await services.groups.GetUserRoleInGroup((long) groupid, (long) playerid);
                    rank = group.rank;
                }
                catch (Exception)
                {
                    
                }

                return "<Value Type=\"integer\">"+rank+"</Value>";
            }

            if (method == "getgrouprole" && playerid != null && groupid != null)
            {
                var groups = await services.groups.GetAllRolesForUser((long) playerid);
                foreach (var group in groups)
                {
                    if (group.groupId == groupid)
                    {
                        return group.name;
                    }
                }

                return "Guest";
            }

            if (method == "isfriendswith" && playerid != null && userid != null)
            {
                var status = (await services.friends.MultiGetFriendshipStatus((long) playerid, new[] {(long) userid})).FirstOrDefault();
                if (status != null && status.status == "Friends")
                {
                    return "<Value Type=\"boolean\">True</Value>";
                }
                return "<Value Type=\"boolean\">False</Value>";

            }

            if (method == "isbestfriendswith")
            {
                return "<Value Type\"boolean\">False</value>";
            }

            throw new NotImplementedException();
        }

        [HttpGetBypass("login/RequestAuth.ashx")]
        public MVC.IActionResult RequestStudioAuth()
        {
            if (userSession is null)
                return Unauthorized();

            var sessionCookie = Request.Cookies[SessionMiddleware.CookieName];
            if (string.IsNullOrWhiteSpace(sessionCookie))
                return Unauthorized();

            var now = DateTimeOffset.UtcNow;
            foreach (var ticket in studioAuthTickets)
            {
                if (ticket.Value.expiresAt <= now)
                    studioAuthTickets.TryRemove(ticket.Key, out _);
            }

            if (studioAuthTickets.Count >= 2048)
                return StatusCode((int)HttpStatusCode.TooManyRequests);

            var ticketId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            studioAuthTickets[ticketId] = new StudioAuthTicket(
                sessionCookie,
                userSession.sessionId,
                now.AddMinutes(1));

            Response.Headers.CacheControl = "no-store";
            Response.Headers["Referrer-Policy"] = "no-referrer";
            var negotiateUrl = $"{Configuration.BaseUrl.TrimEnd('/')}/Login/Negotiate.ashx?suggest={ticketId}";
            return Content(negotiateUrl, "text/plain");
        }

        [HttpGet("login/negotiate.ashx"), HttpGet("login/negotiateasync.ashx")]
        public async Task<MVC.IActionResult> Negotiate([Required, MVC.FromQuery] string suggest)
        {
            Response.Headers.CacheControl = "no-store";
            if (!IsStudioAuthOrigin(Request.Headers["RBXAuthenticationNegotiation"].FirstOrDefault()))
                return Unauthorized();

            if (suggest.Length != 64 || !suggest.All(Uri.IsHexDigit) ||
                !studioAuthTickets.TryRemove(suggest, out var ticket) ||
                ticket.expiresAt <= DateTimeOffset.UtcNow)
                return Unauthorized();

            try
            {
                await services.users.GetSessionById(ticket.sessionId);
            }
            catch (RecordNotFoundException)
            {
                return Unauthorized();
            }

            Response.Cookies.Append(SessionMiddleware.CookieName, ticket.sessionCookie, new CookieOptions
            {
                Secure = Request.IsHttps || !IsDevelopmentEnvironment(),
                HttpOnly = true,
                IsEssential = true,
                Path = "/",
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(364),
            });
            return Ok();
        }

        private static bool IsStudioAuthOrigin(string? header)
        {
            header = header?.Trim().TrimStart(':').Trim();
            if (!Uri.TryCreate(Configuration.BaseUrl, UriKind.Absolute, out var configuredBaseUrl) ||
                !Uri.TryCreate(header, UriKind.Absolute, out var requestedBaseUrl))
                return false;

            return string.Equals(configuredBaseUrl.Scheme, requestedBaseUrl.Scheme, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(configuredBaseUrl.Host, requestedBaseUrl.Host, StringComparison.OrdinalIgnoreCase) &&
                   configuredBaseUrl.Port == requestedBaseUrl.Port;
        }

        private static bool IsDevelopmentEnvironment()
        {
            return string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                "Development",
                StringComparison.OrdinalIgnoreCase);
        }

        [HttpGetBypass("game/GetCurrentUser.ashx")]
        public MVC.ContentResult GetStudioCurrentUser()
        {
            return Content(userSession?.userId.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "0",
                "text/plain");
        }

        [HttpGetBypass("game/logout.aspx")]
        public MVC.IActionResult StudioLogout()
        {
            Response.Cookies.Delete(SessionMiddleware.CookieName, new CookieOptions
            {
                Secure = Request.IsHttps || !IsDevelopmentEnvironment(),
                HttpOnly = true,
                Path = "/",
                SameSite = SameSiteMode.Lax,
            });
            return Ok();
        }

        [HttpGetBypass("ide/welcome")]
        public MVC.IActionResult StudioWelcome()
        {
            return Redirect(userSession == null ? "/auth/login" : "/develop");
        }

        [HttpGetBypass("ide/publishas")]
        [HttpGetBypass("ide/publishgameas")]
        public MVC.IActionResult StudioPublishAs()
        {
            return Redirect(userSession == null ? "/auth/login" : "/internal/create-place");
        }

        [HttpGetBypass("ide/Upload.aspx")]
        public MVC.IActionResult StudioUploadPage()
        {
            return Redirect(userSession == null ? "/auth/login" : "/internal/create-place");
        }

        [HttpGetBypass("game/edit.ashx")]
        public async Task<MVC.ContentResult> EditGameStudio([Required] long PlaceID, long? upload = null,
            long? universeId = null)
        {
            var placeId = upload ?? PlaceID;
            var place = await services.assets.GetAssetCatalogInfo(placeId);
            if (place.assetType != Type.Place ||
                !await services.assets.CanUserModifyItem(placeId, safeUserSession.userId))
            {
                throw new RobloxException(403, 0, "Forbidden");
            }

            var actualUniverseId = await services.games.GetUniverseId(placeId);
            if (universeId is { } requestedUniverseId && requestedUniverseId != actualUniverseId)
                throw new BadRequestException();

            var baseUrl = Configuration.BaseUrl.TrimEnd('/');
            var script = string.Join("\n", new[]
            {
                "local visit = game:GetService(\"Visit\")",
                $"pcall(function() game:SetPlaceID({placeId}) end)",
                $"pcall(function() game:SetUniverseId({actualUniverseId}) end)",
                $"pcall(function() visit:SetUploadUrl(\"{baseUrl}/Data/Upload.ashx?assetid={placeId}\") end)",
                $"game:GetService(\"ScriptInformationProvider\"):SetAssetUrl(\"{baseUrl}/Asset/\")",
                $"game:GetService(\"InsertService\"):SetAssetUrl(\"{baseUrl}/Asset/?id=%d\")",
                $"game:GetService(\"InsertService\"):SetAssetVersionUrl(\"{baseUrl}/Asset/?assetversionid=%d\")",
                $"game:Load(\"{baseUrl}/Asset/?id={placeId}\")",
            });

            return Content(script, "text/plain");
        }

        [HttpPostBypass("Data/Upload.ashx")]
        [MVC.RequestSizeLimit(100 * 1024 * 1024)]
        public async Task<MVC.ContentResult> UploadStudioPlace(long? assetid)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);
            if (assetid is null or <= 0)
                throw new BadRequestException(0, "A place asset ID is required.");

            var place = await services.assets.GetAssetCatalogInfo(assetid.Value);
            if (place.assetType != Type.Place ||
                !await services.assets.CanUserModifyItem(assetid.Value, safeUserSession.userId))
            {
                throw new RobloxException(403, 0, "Forbidden");
            }

            await using var uploadedPlace = new MemoryStream();
            if (Request.HasFormContentType)
            {
                var form = await Request.ReadFormAsync();
                var file = form.Files.FirstOrDefault();
                if (file == null)
                    throw new BadRequestException(0, "A place file is required.");
                await file.CopyToAsync(uploadedPlace);
            }
            else
            {
                await Request.Body.CopyToAsync(uploadedPlace);
            }

            if (uploadedPlace.Length == 0)
                throw new BadRequestException(0, "A place file is required.");

            uploadedPlace.Position = 0;
            if (!await services.assets.ValidateAssetFile(uploadedPlace, Type.Place))
                throw new BadRequestException(0, "The uploaded file is not a valid place.");

            uploadedPlace.Position = 0;
            await using var convertedPlace = await services.assets.ConvertRobloxPlace(uploadedPlace);
            if (convertedPlace.CanSeek)
                convertedPlace.Position = 0;
            await services.assets.CreateAssetVersion(assetid.Value, safeUserSession.userId, convertedPlace);
            services.assets.RenderAsset(assetid.Value, Type.Place);

            return Content(assetid.Value.ToString(), "text/plain");
        }

        [HttpGet("/auth/submit")]
        public MVC.RedirectResult SubmitAuth(string auth)
        {
            return new MVC.RedirectResult("/");
        }

        [HttpGetBypass("placelauncher.ashx")]
        [MVC.HttpPost("placelauncher.ashx")]
        public async Task<dynamic> LaunchGame([Required, MVC.FromQuery] string ticket)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);
            var ip = GetIP();
            var details = services.gameServer.DecodeTicket(ticket, ip);
            var result = await services.gameServer.GetServerForPlace(details.placeId);
            if (result.status == JoinStatus.Joining)
            {
                await Roblox.Metrics.GameMetrics.ReportGameJoinPlaceLauncherReturned(details.placeId);
                return new
                {
                    jobId = result.job,
                    status = (int)result.status,
                    joinScriptUrl = Configuration.BaseUrl + "/Game/join.ashx?ticket=" + HttpUtility.UrlEncode(ticket) +
                                    "&job=" + HttpUtility.UrlEncode(result.job),
                    authenticationUrl = Configuration.BaseUrl + "/Login/Negotiate.ashx",
                    authenticationTicket = ticket,
                    message = (string?)null,
                };
            }

            return new
            {
                jobId = (string?)null,
                status = (int)result.status,
                message = "Waiting for server",
            };
        }

        public static long startUserId {get;set;} = 30;
#if DEBUG
        [HttpGetBypass("/game/get-join-script-debug")]
        public async Task<dynamic> GetJoinScriptDebug(long placeId, long userId = 12)
        {
            //startUserId = 12;
            var result = services.gameServer.CreateTicket(startUserId, placeId, GetIP());
            startUserId++;
            return new
            {
                placeLauncher = $"{Configuration.BaseUrl}/placelauncher.ashx?ticket={HttpUtility.UrlEncode(result)}",
                authenticationTicket = result,
            };
        }
#endif

        [HttpGetBypass("game/join.ashx")]
        public async Task<dynamic> JoinGame(
            [Required, MVC.FromQuery] string ticket,
            [Required, MVC.FromQuery] string job,
            [MVC.FromQuery] bool webClient = false)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);
            var clientIp = GetIP();
            var ticketData = services.gameServer.DecodeTicket(ticket, clientIp);
            var serverData = services.gameServer.DecodeGameServerTicket(job);
            if (ticketData.placeId != serverData.placeId)
                throw new BadRequestException();

            var userId = ticketData.userId;
            var userInfo = await services.users.GetUserById(userId);
            var accountAgeDays = DateTime.UtcNow.Subtract(userInfo.created).Days;
            var statusIs18OrOver = await services.users.Is18Plus(userId);
            var serverAddress = serverData.domain;
            // Completely random. IP and Port don't serve a purpose anymore, other than to make the client code happy.
            var ip = "1.1.1.1";
            var port = 1111;
#if DEBUG
            serverAddress = "localhost:53640";
#endif

            var placeId = serverData.placeId;
            var uni = (await services.games.MultiGetPlaceDetails(new[] { placeId })).First();
            var universeId = uni.universeId;
            var userData = await services.users.GetUserById(userId);
            var username = userData.username;
            var membership = await services.users.GetUserMembership(userId);
            var membershipType = membership?.membershipType ?? MembershipType.None;
            var webSocketScheme = Request.IsHttps ||
                                  string.Equals(Request.Headers["X-Forwarded-Proto"], "https",
                                      StringComparison.OrdinalIgnoreCase)
                ? "wss"
                : "ws";
            var webScheme = webSocketScheme == "wss" ? "https" : "http";
            var webBaseUrl = $"{webScheme}://{Request.Host}";
            var webSocketAddress = $"{webSocketScheme}://{Request.Host}/gameserver/{serverData.serverPort}" +
                                   $"?ticket={HttpUtility.UrlEncode(ticket)}&job={HttpUtility.UrlEncode(job)}";

            var joinConfiguration = new
            {
                ClientPort = 0,
                MachineAddress = webClient ? webSocketAddress : ip,
                WebsocketAddress = webClient ? webSocketAddress : serverAddress,
                ServerPort = webClient ? (Request.Host.Port ?? (webSocketScheme == "wss" ? 443 : 80)) : port,
                PingUrl = "",
                PingInterval = 120,
                UserName = username,
                SeleniumTestMode = false,
                UserId = userId,
                ClientTicket = ticket,
                SuperSafeChat = false,
                PlaceId = placeId,
                MeasurementUrl = "",
                WaitingForCharacterGuid = Guid.NewGuid().ToString(),
                BaseUrl = webClient ? $"{webBaseUrl}/" : Configuration.BaseUrl,
                ChatStyle = "ClassicAndBubble", // "Classic", "Bubble", or "ClassicAndBubble"
                VendorId = 0,
                ScreenShotInfo = "",
                VideoInfo = "",
                CreatorId = uni.builderId,
                CreatorTypeEnum = uni.builderType,
                MembershipType = membershipType,
                AccountAge = accountAgeDays,
                CookieStoreFirstTimePlayKey = "rbx_evt_ftp",
                CookieStoreFiveMinutePlayKey = "rbx_evt_fmp",
                CookieStoreEnabled = true,
                IsRobloxPlace = false, // todo?
                UniverseId = universeId,
                GameId = Guid.Empty.ToString(),
                VirtualVersion = 0,
                DisplayName = username,
                GenerateTeleportJoin = false,
                IsUnknownOrUnder13 = false,
                Is18OrOver = statusIs18OrOver,
                SessionId = Guid.NewGuid().ToString() + "|" + new Guid().ToString() + "|" + "0" + "|" + "127.0.0.1" + "|" + "8" + "|" + DateTime.UtcNow.ToString("O") + "|0|null|null",
                DataCenterId = 0,
                FollowUserId = 0,
                BrowserTrackerId = 0,
                UsePortraitMode = false,
                CharacterAppearance = (webClient ? webBaseUrl : Configuration.BaseUrl) +
                                      "/Asset/CharacterFetch.ashx?userId=" + userId,
            };

            if (!webClient)
                return joinConfiguration;

            var keyPath = Configuration.AyaJoinConfigurationSigningKeyPath;
            if (string.IsNullOrWhiteSpace(keyPath))
                throw new InvalidOperationException("Aya join configuration signing key path is not configured.");

            var signedPayload = "\r\n" + JsonSerializer.Serialize(
                joinConfiguration,
                new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null,
                    Converters = { new JsonStringEnumConverter() },
                });
            using var rsa = RSA.Create();
            rsa.ImportFromPem(System.IO.File.ReadAllText(keyPath));
            var signature = Convert.ToBase64String(rsa.SignData(
                Encoding.UTF8.GetBytes(signedPayload),
                HashAlgorithmName.SHA1,
                RSASignaturePadding.Pkcs1));
            return Content($"--rbxsig%{signature}%{signedPayload}", "text/plain");
        }

        [HttpGetBypass("game/websocket-target")]
        public dynamic GetWebSocketTarget([Required, MVC.FromQuery] string ticket, [Required, MVC.FromQuery] string job)
        {
            if (string.IsNullOrWhiteSpace(Configuration.BotAuthorization) ||
                Request.Headers["bot-auth"].ToString() != Configuration.BotAuthorization)
                throw new BadRequestException();

            var ticketData = services.gameServer.DecodeTicket(ticket, null);
            var serverData = services.gameServer.DecodeGameServerTicket(job);
            if (ticketData.placeId != serverData.placeId ||
                serverData.serverPort is < 53640 or > 53649)
                throw new BadRequestException();

            return new
            {
                serverPort = serverData.serverPort,
            };
        }

        [HttpGetBypass("Asset/CharacterFetch.ashx")]
        public async Task<string> CharacterFetch(long userId)
        {
            var assets = await services.avatar.GetWornAssets(userId);
            return
                $"{Configuration.BaseUrl}/Asset/BodyColors.ashx?userId={userId};{string.Join(";", assets.Select(c => Configuration.BaseUrl + "/Asset/?id=" + c))}";
        }

        private void CheckServerAuth(string auth)
        {
            if (auth != Configuration.GameServerAuthorization)
            {
                Roblox.Metrics.GameMetrics.ReportRccAuthorizationFailure(HttpContext.Request.GetEncodedUrl(),
                    auth, GetRequesterIpRaw(HttpContext));
                throw new BadRequestException();
            }
        }

        [MVC.HttpPost("/gs/activity")]
        public async Task<dynamic> GetGsActivity([Required, MVC.FromBody] ReportActivity request)
        {
            CheckServerAuth(request.authorization);
            var result = await services.gameServer.GetLastServerPing(request.serverId);
            return new
            {
                isAlive = result.HasValue && result.Value >= DateTime.UtcNow.Subtract(TimeSpan.FromMinutes(1)),
                updatedAt = result,
            };
        }

        [MVC.HttpPost("/gs/ping")]
        public async Task ReportServerActivity([Required, MVC.FromBody] ReportActivity request)
        {
            CheckServerAuth(request.authorization);
            await services.gameServer.SetServerPing(request.serverId);
        }

        [MVC.HttpPost("/gs/delete")]
        public async Task DeleteServer([Required, MVC.FromBody] ReportActivity request)
        {
            CheckServerAuth(request.authorization);
            await services.gameServer.DeleteGameServer(request.serverId);
        }

        [MVC.HttpPost("/gs/shutdown")]
        public async Task ShutDownServer([Required, MVC.FromBody] ReportActivity request)
        {
            CheckServerAuth(request.authorization);
            await services.gameServer.ShutDownServer(request.serverId);
        }

        [MVC.HttpPost("/gs/players/report")]
        public async Task ReportPlayerActivity([Required, MVC.FromBody] ReportPlayerActivity request)
        {
            CheckServerAuth(request.authorization);
            if (request.eventType == "Leave")
            {
                await services.gameServer.OnPlayerLeave(request.userId, request.placeId, request.serverId);
            }
            else if (request.eventType == "Join")
            {
                await Roblox.Metrics.GameMetrics.ReportGameJoinSuccess(request.placeId);
                await services.gameServer.OnPlayerJoin(request.userId, request.placeId, request.serverId);
            }
            else
            {
                throw new Exception("Unexpected type " + request.eventType);
            }
        }

        [MVC.HttpPost("/gs/a")]
        public void ReportGS()
        {
            // Doesn't do anything yet. See: services/api/src/controllers/bypass.ts:1473
            return;
        }

        [MVC.HttpPost("/Game/ValidateTicket.ashx")]
        public async Task<string> ValidateClientTicketRcc([Required, MVC.FromBody] ValidateTicketRequest request)
        {
#if DEBUG
            return "true";
#endif
            
            try
            {
                // Below is intentionally caught by local try/catch. RCC could crash if we give a 500 error.
                FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);
                var ticketData = services.gameServer.DecodeTicket(request.ticket, null);
                if (ticketData.userId != request.expectedUserId)
                {
                    // Either bug or someone broke into RCC
                    Roblox.Metrics.GameMetrics.ReportTicketErrorUserIdNotMatchingTicket(request.ticket,
                        ticketData.userId, request.expectedUserId);
                    throw new Exception("Ticket userId does not match expected userId");
                }
                // From TS: it is possible for a client to spoof username or appearance to be empty string, 
                // so make sure you don't do much validation on those params (aside from assertion that it's a string)
                if (request.expectedUsername != null)
                {
                    var userInfo = await services.users.GetUserById(ticketData.userId);
                    if (userInfo.username != request.expectedUsername)
                    {
                        throw new Exception("Ticket username does not match expected username");
                    }
                }

                if (request.expectedAppearanceUrl != null)
                {
                    // will always be format of "http://localhost/Asset/CharacterFetch.ashx?userId=12", NO EXCEPTIONS!
                    var expectedUrl =
                        $"{Roblox.Configuration.BaseUrl}/Asset/CharacterFetch.ashx?userId={ticketData.userId}";
                    if (request.expectedAppearanceUrl != expectedUrl)
                    {
                        throw new Exception("Character URL is bad");
                    }
                }
                
                // Confirm user isn't already in a game
                var gameStatus = (await services.users.MultiGetPresence(new [] {ticketData.userId})).First();
                if (gameStatus.placeId != null && gameStatus.userPresenceType == PresenceType.InGame)
                {
                    // Make sure that the only game they are playing is the one they are trying to join.
                    var playingGames = await services.gameServer.GetGamesUserIsPlaying(ticketData.userId);
                    foreach (var game in playingGames)
                    {
                        if (game.id != request.gameJobId)
                            throw new Exception("User is already playing another game");
                    }
                }

                return "true";
            }
            catch (Exception e)
            {
                Console.WriteLine("[error] Verify ticket failed. Error = {0}\n{1}", e.Message, e.StackTrace);
                return "false";
            }
        }

        [MVC.HttpPost("/game/validate-machine")]
        public dynamic ValidateMachine()
        {
            return new
            {
                success = true,
                message = "",
            };
        }

        [HttpGetBypass("Users/ListStaff.ashx")]
        public async Task<IEnumerable<long>> GetStaffList()
        {
            return (await StaffFilter.GetStaff()).Where(c => c != 12);
        }

        [HttpGetBypass("Users/GetBanStatus.ashx")]
        public async Task<IEnumerable<dynamic>> MultiGetBanStatus(string userIds)
        {

            var ids = userIds.Split(",").Select(long.Parse).Distinct();
            var result = new List<dynamic>();
#if DEBUG
            return ids.Select(c => new
            {
                userId = c,
                isBanned = false,
            });
#else
            var multiGetResult = await services.users.MultiGetAccountStatus(ids);
            foreach (var user in multiGetResult)
            {
                result.Add(new
                {
                    userId = user.userId,
                    isBanned = user.accountStatus != AccountStatus.Ok,
                });
            }

            return result;
#endif
        }

        [HttpGetBypass("Asset/BodyColors.ashx")]
        public async Task<string> GetBodyColors(long userId)
        {
            var colors = await services.avatar.GetAvatar(userId);

            var xsi = XNamespace.Get("http://www.w3.org/2001/XMLSchema-instance");

            var robloxRoot = new XElement("roblox",
                new XAttribute(XNamespace.Xmlns + "xmime", "http://www.w3.org/2005/05/xmlmime"),
                new XAttribute(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance"),
                new XAttribute(xsi + "noNamespaceSchemaLocation", "http://www.roblox.com/roblox.xsd"),
                new XAttribute("version", 4)
            );
            robloxRoot.Add(new XElement("External", "null"));
            robloxRoot.Add(new XElement("External", "nil"));
            var items = new XElement("Item", new XAttribute("class", "BodyColors"));
            var properties = new XElement("Properties");
            // set colors
            properties.Add(new XElement("int", new XAttribute("name", "HeadColor"), colors.headColorId.ToString()));
            properties.Add(new XElement("int", new XAttribute("name", "LeftArmColor"), colors.leftArmColorId.ToString()));
            properties.Add(new XElement("int", new XAttribute("name", "LeftLegColor"), colors.leftLegColorId.ToString()));
            properties.Add(new XElement("string", new XAttribute("name", "Name"), "Body Colors"));
            properties.Add(new XElement("int", new XAttribute("name", "RightArmColor"), colors.rightArmColorId.ToString()));
            properties.Add(new XElement("int", new XAttribute("name", "RightLegColor"), colors.rightLegColorId.ToString()));
            properties.Add(new XElement("int", new XAttribute("name", "TorsoColor"), colors.torsoColorId.ToString()));
            properties.Add(new XElement("bool", new XAttribute("name", "archivable"), "true"));
            // add
            items.Add(properties);
            robloxRoot.Add(items);
            // return as string
            return new XDocument(robloxRoot).ToString();
        }

        [MVC.HttpPost("api/moderation/filtertext/")]
        public dynamic GetModerationText()
        {
            var text = HttpContext.Request.Form["text"].ToString();
            return new
            {
                data = new
                {
                    white = text,
                    black = text,
                },
            };
        }

        private void ValidateBotAuthorization()
        {
#if DEBUG == false
	        if (Request.Headers["bot-auth"].ToString() != Roblox.Configuration.BotAuthorization)
	        {
		        throw new Exception("Internal");
	        }
#endif
        }

        [HttpGetBypass("botapi/migrate-alltypes")]
        public async Task<dynamic> MigrateAllItemsBot([Required, MVC.FromQuery] string url)
        {
            ValidateBotAuthorization();
            return await MigrateItem.MigrateItemFromRoblox(url, false, null, new List<Type>()
            {
                Type.Image,
                Type.Audio,
                Type.Mesh,
                Type.Lua,
                Type.Model,
                Type.Decal,
                Type.Animation,
                Type.SolidModel,
                Type.MeshPart,
                Type.ClimbAnimation,
                Type.DeathAnimation,
                Type.FallAnimation,
                Type.IdleAnimation,
                Type.JumpAnimation,
                Type.RunAnimation,
                Type.SwimAnimation,
                Type.WalkAnimation,
                Type.PoseAnimation,
            }, default, false);
        }

        [HttpGetBypass("botapi/migrate-clothing")]
        public async Task<dynamic> MigrateClothingBot([Required] string assetId)
        {
            ValidateBotAuthorization();
            return await MigrateItem.MigrateItemFromRoblox(assetId, true, 5, new List<Models.Assets.Type>() { Models.Assets.Type.TeeShirt, Models.Assets.Type.Shirt, Models.Assets.Type.Pants });
        }

        [HttpGetBypass("/apisite/clientsettings/Setting/QuietGet/ClientAppSettings")]
        [HttpGetBypass("/apisite/clientsettings/Setting/QuietGet/RccAppSettings")]
        [HttpGetBypass("/apisite/clientsettings/Setting/QuietGet/FireFoxAppSettings")]
        [HttpGetBypass("/apisite/clientsettings/Setting/QuietGet/ChromeAppSettings")]
        public Dictionary<string,dynamic> GetAppSettings(string? apiKey = null)
        {
            var url = HttpContext.Request.GetEncodedUrl().ToLowerInvariant();
            var isFirefox = url.Contains("firefox");
            var isChrome = !isFirefox && url.Contains("chrome");
            var isClient = url.Contains("clientappsettings");
            var isRcc = !isClient && url.Contains("rccappsettings") && apiKey == "1234";
            
            // Allowed values: string, int, boolean
            var flags = new FastFlagResult().AddFlags(new List<IFastFlag>
            {
                new FastFlag("FlagsLoaded", true),
                new DFastFlag("SDLRelativeMouseEnabled", true),
                new DFastFlag("SDLMousePanningFixed", true),
                new DFastFlag("OLResetPositionOnLoopStart", true, isChrome),
                new DFastFlag("OLIgnoreErrors", false),
                new FastFlag("Is18OrOverEnabled", true),
                new FastFlag("KickEnabled", true),
            });
            
            return flags.ToDictionary();
        }

        [HttpGetBypass("BuildersClub/Upgrade.ashx")]
        public MVC.IActionResult UpgradeNow()
        {
            return new MVC.RedirectResult("/internal/membership");
        }

        [HttpGetBypass("abusereport/UserProfile"), HttpGetBypass("abusereport/asset"), HttpGetBypass("abusereport/user"), HttpGetBypass("abusereport/users")]
        public MVC.IActionResult ReportAbuseRedirect()
        {
            return new MVC.RedirectResult("/internal/report-abuse");
        }

        [HttpGetBypass("/info/blog")]
        public MVC.IActionResult RedirectToUpdates()
        {
            return new MVC.RedirectResult("/internal/updates");
        }

        [HttpGetBypass("/my/economy-status")]
        public dynamic GetEconomyStatus()
        {
            return new
            {
                isMarketplaceEnabled = true,
                isMarketplaceEnabledForAuthenticatedUser = true,
                isMarketplaceEnabledForUser = true,
                isMarketplaceEnabledForGroup = true,
            };
        }

        [HttpGetBypass("/currency/balance")]
        public async Task<dynamic> GetBalance()
        {
            return await services.economy.GetBalance(CreatorType.User, safeUserSession.userId);
        }

        [HttpGetBypass("/ownership/hasasset")]
        public async Task<string> DoesOwnAsset(long userId, long assetId)
        {
            return (await services.users.GetUserAssets(userId, assetId)).Any() ? "true" : "false";
        }

        [HttpPostBypass("persistence/increment")]
        public async Task<dynamic> IncrementPersistence(long placeId, string key, string type, string scope, string target, int value)
        {
            // increment?placeId=%i&key=%s&type=%s&scope=%s&target=&value=%i
            
            if (!IsRcc())
                throw new RobloxException(400, 0, "BadRequest");
            
            return new
            {
                data = (object?) null,
            };
        }

        [HttpPostBypass("persistence/getSortedValues")]
        public async Task<dynamic> GetSortedPersistenceValues(long placeId, string type, string scope, string key, int pageSize, bool ascending, int inclusiveMinValue = 0, int inclusiveMaxValue = 0)
        {
            // persistence/getSortedValues?placeId=0&type=sorted&scope=global&key=Level%5FHighscores20&pageSize=10&ascending=False"
            // persistence/set?placeId=124921244&key=BF2%5Fds%5Ftest&&type=standard&scope=global&target=BF2%5Fds%5Fkey%5Ftmp&valueLength=31
            
            if (!IsRcc())
                throw new RobloxException(400, 0, "BadRequest");
            
            return new
            {
                data = new
                {
                    Entries = ArraySegment<int>.Empty,
                    ExclusiveStartKey = (string?)null,
                },
            };
        }

        [HttpPostBypass("persistence/getv2")]
        public async Task<dynamic> GetPersistenceV2(long placeId, string type, string scope)
        {
            var rawBody = await new StreamReader(Request.Body).ReadToEndAsync();
            if (rawBody.StartsWith("&"))
            {
                rawBody = rawBody.Substring(1);
            }
            // getV2?placeId=%i&type=%s&scope=%s
            // Expected format is:
            //	{ "data" : 
            //		[
            //			{	"Value" : value,
            //				"Scope" : scope,							
            //				"Key" : key,
            //				"Target" : target
            //			}
            //		]
            //	}
            // or for non-existing key:
            // { "data": [] }
            
            // for no sub key:
            // Expected format is:
            //	{ "data" : value }
            Console.WriteLine("Request = {0}", rawBody);
            using var ds = ServiceProvider.GetOrCreate<DataStoreService>();
            var requests = rawBody.Split("\n").Where(c => !string.IsNullOrWhiteSpace(c)).Distinct();
            
            var result = new List<GetKeyEntry>();
            foreach (var request in requests)
            {
                var des = JsonSerializer.Deserialize<GetKeyScope>(request);
                
                var res = await ds.Get(placeId, type, des.scope ?? scope, des.key, des.target);
                if (!string.IsNullOrWhiteSpace(res))
                    result.Add(new GetKeyEntry()
                    {
                        Key = des.key,
                        Scope = des.scope ?? scope,
                        Target =des.target,
                        Value = res,
                    });
            }

            if (!IsRcc())
                throw new RobloxException(400, 0, "BadRequest");
            
            return new
            {
                data = result,
            };
        }

        [HttpPostBypass("persistence/set")]
        public async Task<dynamic> Set(long placeId, string key, string type, string scope, string target, int valueLength, [Required, MVC.FromBody] SetRequest request)
        {
            // { "data" : value }
            if (!IsRcc())
                throw new RobloxException(400, 0, "BadRequest");
            await ServiceProvider.GetOrCreate<DataStoreService>()
                .Set(placeId, target, type, scope, key, valueLength, request.data);
            
            return new
            {
                data = request.data,
            };
        }
    }
}

