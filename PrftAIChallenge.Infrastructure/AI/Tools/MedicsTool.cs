using System.ComponentModel;
using System.Diagnostics;
using Microsoft.SemanticKernel;

namespace PrftAIChallenge.Infrastructure.AI.Tools;

public class MedicsTool(string baseUrl)
{
    private readonly HttpClient _httpClient = new();

    [KernelFunction("GetDoctors")]
    [Description("Returns a list of doctors base on the defined specialtyCode")]
    public async Task<string> GetDoctors(string specialtyCode)
    {
        var requestUrl = $"{baseUrl}/doctors/";
        var url = string.IsNullOrEmpty(specialtyCode)
            ? requestUrl
            : $"{requestUrl}?specialtyCode={Uri.EscapeDataString(specialtyCode)}";

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("accept", "application/json");

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception)
        {
            return "Error getting doctors: ";
        }
    }
    
    [KernelFunction("GetAvailableAppointments")]
    [Description("Returns available appointments for a specific doctor and month number, if month is not provided it will use the current month.")]
    public async Task<string> GetAvailableAppointments(int doctorId, int month = -1)
    {
        var requestUrl = $"{baseUrl}/appointments/available/";
        var url = $"{requestUrl}?doctor_id={doctorId}";
        if (month != -1)
        {
            url += $"&month={month}";
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("accept", "application/json");

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception)
        {
            return "Error getting available appointments: ";
        }
    }
    
    [KernelFunction("GetAvailableAppointmentsBySpecialty")]
    [Description("Returns available appointments for a given specialtyCode and month number. If month is not provided, it uses the current month.")]
    public async Task<string> GetAvailableAppointmentsBySpecialty(string specialtyCode, int month = -1)
    {
        var requestUrl = $"{baseUrl}/appointments/available_by_specialty/";
        var url = $"{requestUrl}?specialtyCode={Uri.EscapeDataString(specialtyCode)}";
        if (month != -1)
        {
            url += $"&month={month}";
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("accept", "application/json");

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception)
        {
            return "Error getting available appointments by specialty: ";
        }
    }
    
    [KernelFunction("GetMyAppointments")]
    [Description("Returns the user's appointments for a given month number. If month is not provided, it uses the current month.")]
    public async Task<string> GetMyAppointments(int month = -1)
    {
        var requestUrl = $"{baseUrl}/appointments/my-appointments/";
        var url = requestUrl;
        var activity = Activity.Current;
        var userEmail = activity?.GetTagItem("email")?.ToString();
        if (string.IsNullOrEmpty(userEmail))
        {
            return "there is an error getting user information";
        }
        if (month != -1)
        {
            url += $"?month={month}";
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("accept", "application/json");
            request.Headers.Add("user-email", userEmail);

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception)
        {
            return "Error getting my appointments";
        }
    }
    
    [KernelFunction("BookAppointment")]
    [Description("Books an appointment for the user with the given doctor and appointment IDs.")]
    public async Task<string> BookAppointment(int doctorId, int appointmentId)
    {
        var url = $"{baseUrl}/appointments/book/";
        var activity = Activity.Current;
        var userEmail = activity?.GetTagItem("email")?.ToString();
        if (string.IsNullOrEmpty(userEmail))
        {
            return "there is an error getting user information";
        }
        
        var payload = new
        {
            doctor_id = doctorId,
            appointment_id = appointmentId
        };
        var json = System.Text.Json.JsonSerializer.Serialize(payload);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
            request.Headers.Add("accept", "application/json");
            request.Headers.Add("user-email", userEmail);

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception)
        {
            return "Error booking appointment";
        }
    }
    
    [KernelFunction("DeleteAppointment")]
    [Description("Deletes an appointment by its ID for the user.")]
    public async Task<string> DeleteAppointment(int appointmentId)
    {
        var url = $"{baseUrl}/appointments/{appointmentId}";
        var activity = Activity.Current;
        var userEmail = activity?.GetTagItem("email")?.ToString();
        if (string.IsNullOrEmpty(userEmail))
        {
            return "there is an error getting user information";
        }
        
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, url);
            request.Headers.Add("accept", "application/json");
            request.Headers.Add("user-email", userEmail);

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception)
        {
            return "Error deleting appointment";
        }
    }
}
