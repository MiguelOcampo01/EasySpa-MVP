using System.Security.Claims;
using EasySpa.Shared.Dtos;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Text.Json;

namespace EasySpa.Web.Extensions
{
    public class CustomAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly IJSRuntime _jsRuntime;
        private ClaimsPrincipal _anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        public CustomAuthenticationStateProvider(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                var userSessionJson = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "userSession");
                if (string.IsNullOrWhiteSpace(userSessionJson))
                    return await Task.FromResult(new AuthenticationState(_anonymous));

                var userSession = JsonSerializer.Deserialize<LoginResponseDto>(userSessionJson);
                if (userSession == null)
                    return await Task.FromResult(new AuthenticationState(_anonymous));

                var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim>
                {
                    new Claim(ClaimTypes.Name, userSession.NombreCompleto),
                    new Claim(ClaimTypes.Email, userSession.CorreoElectronico),
                    new Claim(ClaimTypes.Role, userSession.Rol),
                    new Claim("IdUser", userSession.IdUser.ToString()),
                    new Claim("IdPerfil", userSession.IdPerfil?.ToString() ?? string.Empty)
                }, "JwtAuth"));

                return await Task.FromResult(new AuthenticationState(claimsPrincipal));
            }
            catch
            {
                return await Task.FromResult(new AuthenticationState(_anonymous));
            }
        }

        public async Task UpdateAuthenticationState(LoginResponseDto? userSession)
        {
            ClaimsPrincipal claimsPrincipal;

            if (userSession != null)
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "userSession", JsonSerializer.Serialize(userSession));
                claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim>
                {
                    new Claim(ClaimTypes.Name, userSession.NombreCompleto),
                    new Claim(ClaimTypes.Email, userSession.CorreoElectronico),
                    new Claim(ClaimTypes.Role, userSession.Rol),
                    new Claim("IdUser", userSession.IdUser.ToString()),
                    new Claim("IdPerfil", userSession.IdPerfil?.ToString() ?? string.Empty)
                }, "JwtAuth"));
            }
            else
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "userSession");
                claimsPrincipal = _anonymous;
            }

            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(claimsPrincipal)));
        }
    }
}
