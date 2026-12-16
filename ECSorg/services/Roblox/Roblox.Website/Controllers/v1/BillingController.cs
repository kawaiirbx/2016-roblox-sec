using System.ComponentModel.DataAnnotations;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Roblox.Exceptions;
using Roblox.Models.Assets;
using Roblox.Models.Economy;

namespace Roblox.Website.Controllers;

[ApiController]
[Route("/apisite/billing/v1")]
public class BillingControllerV1 : ControllerBase
{
    private sealed class PromoCodeEntry
    {
        public long id { get; set; }
        public string rewardType { get; set; } = string.Empty;
        public long? amount { get; set; }
        public long? assetId { get; set; }
    }

    public sealed class RedeemPromoCodeRequest
    {
        public string code { get; set; } = string.Empty;
    }

    private sealed class PromoAssetEntry
    {
        public string name { get; set; } = string.Empty;
    }

    public sealed class PromoRedeemResponse
    {
        public bool success { get; set; }
        public string? errorMsg { get; set; }
        public string? successMsg { get; set; }
    }

    [HttpGet("credit")]
    public dynamic GetUserCredit()
    {
        return new
        {
            balanace = 0,
            robuxAmount = 0,
            canRedeemCreditForRobux = false,
        };
    }

    [HttpGet("paymentmethods")]
    public dynamic GetPaymentMethods()
    {
        return new
        {
            redirectUrl = "https://www.roblox.com:443/premium/membership",
            selectedProduct = (string?)null,
            loggedIn = false,
            currentCredit = 0,
            paymentMethodsVisibility = (string?)null,
            isNewRobuxIconEnabled = false,
            isStarcodeV2Enabled = false,
            allowCreditForRenewingPurchases = false,
            isU13FraudMessageV2Enabled = false,
            isParentalAuthorization13To17Enabled = false,
        };
    }

    [HttpPost("promocodes/redeem")]
    public async Task<PromoRedeemResponse> RedeemPromoCode([Required, FromBody] RedeemPromoCodeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.code))
            return InvalidCode();
        var code = request.code.Trim().ToUpperInvariant();
        if (code.Length is < 3 or > 32)
            return InvalidCode();

        var userId = safeUserSession.userId;
        return await services.users.InTransaction(async transaction =>
        {
            var db = services.users.db;
            var promo = await db.QuerySingleOrDefaultAsync<PromoCodeEntry>(
                "SELECT id, reward_type as rewardType, amount, asset_id as assetId FROM promo_code WHERE code = :code AND is_active = TRUE FOR UPDATE",
                new { code },
                transaction);
            if (promo == null)
                return InvalidCode();

            var hasRedeemed = await db.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM promo_code_redemption WHERE promo_code_id = :promo_code_id AND user_id = :user_id)",
                new { promo_code_id = promo.id, user_id = userId },
                transaction);
            if (hasRedeemed)
            {
                return new PromoRedeemResponse
                {
                    success = false,
                    errorMsg = "You have already redeemed this code.",
                };
            }

            string successMessage;
            if (promo.rewardType is "robux" or "tickets")
            {
                if (promo.amount is null or <= 0)
                    throw new InvalidOperationException("Promo code has an invalid currency reward.");

                var currency = promo.rewardType == "robux" ? CurrencyType.Robux : CurrencyType.Tickets;
                var balanceColumn = currency == CurrencyType.Robux ? "balance_robux" : "balance_tickets";
                var updatedRows = await db.ExecuteAsync(
                    $"UPDATE user_economy SET {balanceColumn} = {balanceColumn} + :amount WHERE user_id = :user_id",
                    new { amount = promo.amount.Value, user_id = userId },
                    transaction);
                if (updatedRows != 1)
                    throw new InvalidOperationException("Could not apply promo code currency reward to user.");

                await db.ExecuteAsync(
                    "INSERT INTO user_transaction (type, currency_type, amount, user_id_one, user_id_two) VALUES (:type, :currency_type, :amount, :user_id, 1)",
                    new
                    {
                        type = PurchaseType.Commission,
                        currency_type = currency,
                        amount = promo.amount.Value,
                        user_id = userId,
                    },
                    transaction);
                successMessage = $"You received {promo.amount.Value:N0} {(currency == CurrencyType.Robux ? "Robux" : "Tix")}.";
            }
            else if (promo.rewardType == "asset" && promo.assetId is > 0)
            {
                var asset = await db.QuerySingleOrDefaultAsync<PromoAssetEntry>(
                    "SELECT name FROM asset WHERE id = :asset_id AND asset_type = :asset_type AND moderation_status = :moderation_status",
                    new
                    {
                        asset_id = promo.assetId.Value,
                        asset_type = Roblox.Models.Assets.Type.Hat,
                        moderation_status = ModerationStatus.ReviewApproved,
                    },
                    transaction);
                if (asset == null)
                    throw new InvalidOperationException("Promo code hat reward is no longer available.");
                var alreadyOwned = await db.ExecuteScalarAsync<bool>(
                    "SELECT EXISTS(SELECT 1 FROM user_asset WHERE user_id = :user_id AND asset_id = :asset_id)",
                    new { user_id = userId, asset_id = promo.assetId.Value },
                    transaction);
                if (alreadyOwned)
                {
                    return new PromoRedeemResponse
                    {
                        success = false,
                        errorMsg = "You already own this hat.",
                    };
                }

                await db.ExecuteAsync(
                    "INSERT INTO user_asset (user_id, asset_id) VALUES (:user_id, :asset_id)",
                    new { user_id = userId, asset_id = promo.assetId.Value },
                    transaction);
                successMessage = $"You received {asset.name}.";
            }
            else
            {
                throw new InvalidOperationException("Promo code has an invalid reward.");
            }

            await db.ExecuteAsync(
                "INSERT INTO promo_code_redemption (promo_code_id, user_id) VALUES (:promo_code_id, :user_id)",
                new { promo_code_id = promo.id, user_id = userId },
                transaction);

            return new PromoRedeemResponse
            {
                success = true,
                successMsg = successMessage,
            };
        });
    }

    private static PromoRedeemResponse InvalidCode()
    {
        return new PromoRedeemResponse
        {
            success = false,
            errorMsg = "Invalid or inactive promo code.",
        };
    }
}