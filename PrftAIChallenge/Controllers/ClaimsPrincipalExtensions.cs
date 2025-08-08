using System.Security.Claims;
using System.Text.Json;

namespace PrftAIChallenge.Controllers;

public static class ClaimsPrincipalExtensions
{
    public static string? GetFirebaseEmail(this ClaimsPrincipal user)
    {
        var firebaseClaim = user.FindFirst("firebase");
        if (firebaseClaim == null)
        {
            return null;
        }

        try
        {
            using var firebaseData = JsonDocument.Parse(firebaseClaim.Value);
                
            var identitiesElement = firebaseData.RootElement.GetProperty("identities");
                
            var emailElement = identitiesElement.GetProperty("email");

            if (emailElement.ValueKind == JsonValueKind.Array && emailElement.GetArrayLength() > 0)
            {
                return emailElement[0].GetString();
            }
        }
        catch (Exception)
        {
            return null;
        }

        return null;
    }
}