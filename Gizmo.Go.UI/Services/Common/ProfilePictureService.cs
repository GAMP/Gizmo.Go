using Gizmo.Go.Core.Models.Auth;
using Gizmo.Go.Core.Services;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.Services.Common
{
    /// <inheritdoc cref="IProfilePictureService"/>
    public sealed class ProfilePictureService : IProfilePictureService, IDisposable
    {
        private readonly IAuthService _authService;
        private readonly IUserProfileService _userProfileService;
        private readonly ILogger<ProfilePictureService> _logger;

        // canceled on every auth state change, so the picture of a previous user is never applied
        private CancellationTokenSource _sessionCts = new();

        public ProfilePictureService(
            IAuthService authService,
            IUserProfileService userProfileService,
            ILogger<ProfilePictureService> logger)
        {
            _authService = authService;
            _userProfileService = userProfileService;
            _logger = logger;

            _authService.StateChanged += OnAuthStateChanged;

            if (_authService.State == AuthState.Authenticated)
                _ = LoadAsync(_sessionCts.Token);
        }

        public string? DataUrl { get; private set; }

        public event EventHandler? Changed;

        private void OnAuthStateChanged(object? sender, AuthState state)
        {
            _sessionCts.Cancel();
            _sessionCts.Dispose();
            _sessionCts = new CancellationTokenSource();

            SetDataUrl(null);

            if (state == AuthState.Authenticated)
                _ = LoadAsync(_sessionCts.Token);
        }

        private async Task LoadAsync(CancellationToken cancellationToken)
        {
            try
            {
                var profile = await _userProfileService.GetWithPictureAsync(cancellationToken);
                if (!cancellationToken.IsCancellationRequested)
                    SetDataUrl(CreateDataUrl(profile.Picture));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                // the avatar falls back to the initials
                _logger.LogError(ex, "Cannot load the profile picture.");
            }
        }

        private void SetDataUrl(string? dataUrl)
        {
            if (DataUrl == dataUrl)
                return;

            DataUrl = dataUrl;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        // only PNG and JPEG are shown, recognized by their signature
        private static string? CreateDataUrl(byte[]? picture)
        {
            if (picture is null)
                return null;

            ReadOnlySpan<byte> bytes = picture;
            if (bytes.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
                return $"data:image/png;base64,{Convert.ToBase64String(picture)}";
            if (bytes.StartsWith<byte>([0xFF, 0xD8, 0xFF]))
                return $"data:image/jpeg;base64,{Convert.ToBase64String(picture)}";

            return null;
        }

        public void Dispose()
        {
            _authService.StateChanged -= OnAuthStateChanged;
            _sessionCts.Cancel();
            _sessionCts.Dispose();
        }
    }
}
