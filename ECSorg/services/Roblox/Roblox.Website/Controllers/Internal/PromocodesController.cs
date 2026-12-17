using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using Roblox.Exceptions;
using Roblox.Models.Assets;
using Roblox.Models.Staff;
using Roblox.Services.Exceptions;
using Roblox.Website.Filters;
using Type = Roblox.Models.Assets.Type;

namespace Roblox.Website.Controllers;

[ApiController]
[Route("/apisite/promotions/v1")]
public class PromocodesController : ControllerBase
{
    private NpgsqlConnection db => services.assets.db;

    [HttpPost("redeem")]
    public async Task<IActionResult> Redeem([Required, FromBody] RedeemPromocodeRequest request)
    {
        var code = request.code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || !Regex.IsMatch(code, "^[A-Z0-9_-]{3,32}$"))
            throw new BadRequestException(0, "Enter a valid promocode");

        var userId = safeUserSession.userId;
        return await services.assets.InTransaction<IActionResult>(async transaction =>
        {
            var promo = await db.QuerySingleOrDefaultAsync<PromocodeRecord>(
                "SELECT id, reward_type AS rewardType, reward_amount AS rewardAmount, asset_id AS assetId, reward_type_2 AS rewardType2, reward_amount_2 AS rewardAmount2, asset_id_2 AS assetId2, max_redemptions AS maxRedemptions, is_active AS isActive FROM promocode WHERE code = :code FOR UPDATE",
                new { code }, transaction);

            if (promo == null || !promo.isActive)
                throw new BadRequestException(0, "This promocode is invalid or inactive");

            if (promo.rewardType2 != null && !IsCompatibleRewardPair(promo.rewardType, promo.rewardType2))
                throw new RobloxException(500, 0, "Promocode reward combination is invalid");

            var alreadyRedeemed = await db.ExecuteScalarAsync<bool>(
                "SELECT EXISTS (SELECT 1 FROM promocode_redemption WHERE promocode_id = :promocode_id AND user_id = :user_id)",
                new { promocode_id = promo.id, user_id = userId }, transaction);
            if (alreadyRedeemed)
                throw new BadRequestException(0, "You have already redeemed this promocode");

            var redemptionCount = await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM promocode_redemption WHERE promocode_id = :promocode_id",
                new { promocode_id = promo.id }, transaction);
            if (redemptionCount >= promo.maxRedemptions)
                throw new BadRequestException(0, "This promocode has reached its redemption limit");

            var rewardDescription = await ApplyRewardAsync(
                promo.rewardType,
                promo.rewardAmount,
                promo.assetId,
                userId,
                transaction);
            if (promo.rewardType2 != null)
            {
                var secondRewardDescription = await ApplyRewardAsync(
                    promo.rewardType2,
                    promo.rewardAmount2,
                    promo.assetId2,
                    userId,
                    transaction);
                rewardDescription += " + " + secondRewardDescription;
            }

            await db.ExecuteAsync(
                "INSERT INTO promocode_redemption (promocode_id, user_id) VALUES (:promocode_id, :user_id)",
                new { promocode_id = promo.id, user_id = userId }, transaction);
            return Ok(new { success = true, reward = rewardDescription });
        });
    }

    private async Task<string> ApplyRewardAsync(
        string rewardType,
        long? rewardAmount,
        long? assetId,
        long userId,
        NpgsqlTransaction transaction)
    {
        if (rewardType is "Robux" or "Tickets")
        {
            var balanceColumn = rewardType == "Robux" ? "balance_robux" : "balance_tickets";
            var amount = rewardAmount.GetValueOrDefault();
            if (amount is < 1 or > 10000000 || assetId != null)
                throw new RobloxException(500, 0, "Promocode currency reward is invalid");

            var updated = await db.ExecuteAsync(
                $"UPDATE user_economy SET {balanceColumn} = {balanceColumn} + :amount WHERE user_id = :user_id AND {balanceColumn} <= 2147483647 - :amount",
                new { amount, user_id = userId }, transaction);
            if (updated != 1)
                throw new BadRequestException(0, "Your currency balance cannot accept this reward");

            return $"{amount:N0} {rewardType}";
        }

        if (rewardType == "Asset" && assetId is > 0 && rewardAmount == null)
        {
            var assetType = await db.ExecuteScalarAsync<int?>(
                "SELECT asset_type FROM asset WHERE id = :asset_id",
                new { asset_id = assetId }, transaction);
            if (assetType != (int)Type.Hat)
                throw new RobloxException(500, 0, "Promocode hat reward is no longer available");

            await db.ExecuteAsync(
                "INSERT INTO user_asset (asset_id, user_id) VALUES (:asset_id, :user_id)",
                new { asset_id = assetId, user_id = userId }, transaction);
            return "Hat asset " + assetId;
        }

        throw new RobloxException(500, 0, "Promocode reward is invalid");
    }

    [HttpGet("/admin-api/api/promocodes"), StaffFilter(Access.ManagePromocodes)]
    public async Task<IEnumerable<object>> GetPromocodes()
    {
        return await db.QueryAsync(
            "SELECT p.id, p.code, p.reward_type AS \"rewardType\", p.reward_amount AS \"rewardAmount\", p.asset_id AS \"assetId\", p.reward_type_2 AS \"rewardType2\", p.reward_amount_2 AS \"rewardAmount2\", p.asset_id_2 AS \"assetId2\", p.max_redemptions AS \"maxRedemptions\", p.created_at AS \"createdAt\", p.is_active AS \"isActive\", COUNT(r.id)::int AS \"redemptionCount\" FROM promocode p LEFT JOIN promocode_redemption r ON r.promocode_id = p.id GROUP BY p.id ORDER BY p.created_at DESC");
    }

    [HttpGet("/admin-api/api/promocodes/{id:long}/redemptions"), StaffFilter(Access.ManagePromocodes)]
    public async Task<IActionResult> GetPromocodeRedemptions(long id)
    {
        var exists = await db.ExecuteScalarAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM promocode WHERE id = :id)",
            new { id });
        if (!exists)
            return NotFound();

        var redemptions = await db.QueryAsync(
            "SELECT r.user_id AS \"userId\", u.username, r.redeemed_at AS \"redeemedAt\" FROM promocode_redemption r LEFT JOIN \"user\" u ON u.id = r.user_id WHERE r.promocode_id = :id ORDER BY r.redeemed_at DESC",
            new { id });
        return Ok(redemptions);
    }

    [HttpDelete("/admin-api/api/promocodes/{id:long}"), StaffFilter(Access.ManagePromocodes)]
    public async Task<IActionResult> DeactivatePromocode(long id)
    {
        var updated = await db.ExecuteAsync(
            "UPDATE promocode SET is_active = false WHERE id = :id AND is_active = true",
            new { id });
        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpPost("/admin-api/api/promocodes"), StaffFilter(Access.ManagePromocodes)]
    public async Task<IActionResult> CreatePromocode([Required, FromBody] CreatePromocodeRequest request)
    {
        if (request.maxRedemptions is < 1 or > 1000000)
            throw new StaffException("Redemption limit must be between 1 and 1,000,000");

        var rewardType = request.rewardType?.Trim();
        if (rewardType is not ("Robux" or "Tickets" or "Asset"))
            throw new StaffException("Choose Robux, Tickets, or Hat");

        await ValidateRewardAsync(rewardType, request.rewardAmount, request.assetId);

        var rewardType2 = string.IsNullOrWhiteSpace(request.rewardType2) ? null : request.rewardType2.Trim();
        if (rewardType2 == null)
        {
            if (request.rewardAmount2 != null || request.assetId2 != null)
                throw new StaffException("Choose a second reward type or clear its amount and asset ID");
        }
        else
        {
            if (rewardType2 is not ("Robux" or "Tickets" or "Asset"))
                throw new StaffException("Choose Robux, Tickets, or Hat for the second reward");
            if (!IsCompatibleRewardPair(rewardType, rewardType2))
                throw new StaffException("Choose one of Tix + Robux, Robux + hat, or hat + Tix");
            await ValidateRewardAsync(rewardType2, request.rewardAmount2, request.assetId2);
        }

        var isRandom = string.IsNullOrWhiteSpace(request.code);
        var code = isRandom ? string.Empty : request.code!.Trim().ToUpperInvariant();
        if (!isRandom && !Regex.IsMatch(code, "^[A-Z0-9_-]{3,32}$"))
            throw new StaffException("Custom codes must be 3-32 letters, numbers, underscores, or hyphens");

        for (var attempt = 0; attempt < (isRandom ? 5 : 1); attempt++)
        {
            if (isRandom)
                code = "KW-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12));

            try
            {
                var id = await db.ExecuteScalarAsync<long>(
                    "INSERT INTO promocode (code, reward_type, reward_amount, asset_id, reward_type_2, reward_amount_2, asset_id_2, max_redemptions, created_by) VALUES (:code, :reward_type, :reward_amount, :asset_id, :reward_type_2, :reward_amount_2, :asset_id_2, :max_redemptions, :created_by) RETURNING id",
                    new
                    {
                        code,
                        reward_type = rewardType,
                        reward_amount = request.rewardAmount,
                        asset_id = request.assetId,
                        reward_type_2 = rewardType2,
                        reward_amount_2 = rewardType2 == null ? null : request.rewardAmount2,
                        asset_id_2 = rewardType2 == null ? null : request.assetId2,
                        max_redemptions = request.maxRedemptions,
                        created_by = safeUserSession.userId,
                    });
                return Ok(new { id, code });
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                if (!isRandom)
                    throw new StaffException("That promocode already exists");
            }
        }

        throw new RobloxException(500, 0, "Could not generate a unique promocode");
    }

    private async Task ValidateRewardAsync(string rewardType, long? rewardAmount, long? assetId)
    {
        if (rewardType is "Robux" or "Tickets")
        {
            if (rewardAmount is < 1 or > 10000000 || assetId != null)
                throw new StaffException("Currency rewards must be between 1 and 10,000,000 per redemption");
            return;
        }

        if (assetId is null or <= 0 || rewardAmount != null)
            throw new StaffException("Enter a valid hat asset ID");

        var assetType = await db.ExecuteScalarAsync<int?>(
            "SELECT asset_type FROM asset WHERE id = :asset_id",
            new { asset_id = assetId });
        if (assetType != (int)Type.Hat)
            throw new StaffException("Asset ID must belong to a hat");
    }

    private static bool IsCompatibleRewardPair(string rewardType, string rewardType2)
    {
        return (rewardType, rewardType2) is
            ("Robux", "Tickets") or ("Tickets", "Robux") or
            ("Robux", "Asset") or ("Asset", "Robux") or
            ("Asset", "Tickets") or ("Tickets", "Asset");
    }

    private sealed class PromocodeRecord
    {
        public long id { get; set; }
        public string rewardType { get; set; } = string.Empty;
        public long? rewardAmount { get; set; }
        public long? assetId { get; set; }
        public string? rewardType2 { get; set; }
        public long? rewardAmount2 { get; set; }
        public long? assetId2 { get; set; }
        public int maxRedemptions { get; set; }
        public bool isActive { get; set; }
    }
}

public sealed class RedeemPromocodeRequest
{
    [Required]
    public string? code { get; set; }
}

public sealed class CreatePromocodeRequest
{
    public string? code { get; set; }
    [Required]
    public string? rewardType { get; set; }
    public long? rewardAmount { get; set; }
    public long? assetId { get; set; }
    public string? rewardType2 { get; set; }
    public long? rewardAmount2 { get; set; }
    public long? assetId2 { get; set; }
    [Range(1, 1000000)]
    public int maxRedemptions { get; set; }
}
