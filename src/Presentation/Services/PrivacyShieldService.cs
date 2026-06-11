using System;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Presentation.UI.ViewModels;

namespace OS.Presentation.Services
{
    /// <summary>
    /// Service that controls the Privacy Shield UI overlay.
    /// It raises activation/deactivation events and manipulates the overlay via the view model.
    /// </summary>
    public class PrivacyShieldService : IPrivacyShieldService
    {
        private readonly Dispatcher _uiDispatcher;
        private readonly PrivacyShieldViewModel _viewModel;
        private readonly IServiceProvider _serviceProvider;
        private bool _isActive;
        private string? _currentUserId;
        private DispatcherTimer? _autoHideTimer;

        public event EventHandler? ShieldActivated;
        public event EventHandler? ShieldDeactivated;

        public PrivacyShieldService(PrivacyShieldViewModel viewModel, IServiceProvider serviceProvider)
        {
            _uiDispatcher = Dispatcher.CurrentDispatcher;
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        public void Start(TimeSpan inactivityThreshold)
        {
            if (_isActive) return;
            _isActive = true;
            _uiDispatcher.Invoke(() =>
            {
                _viewModel.IsVisible = true;
                ShieldActivated?.Invoke(this, EventArgs.Empty);
            });
            var auditService = _serviceProvider.GetService<IAuditService>();
            if (auditService != null)
            {
                auditService.LogInfoAsync("PRIVACY_SHIELD", "ACTIVATED", $"Shield activated after {inactivityThreshold.TotalMinutes * 0.5} minutes of inactivity.", _currentUserId).ConfigureAwait(false);
            }

            // Safety timer to hide in case the session ends before user activity.
            _autoHideTimer = new DispatcherTimer { Interval = inactivityThreshold };
            _autoHideTimer.Tick += (s, e) => HideShield();
            _autoHideTimer.Start();
        }

        public void Stop()
        {
            HideShield();
        }

        public void ResetActivity()
        {
            // Immediate hide on any activity.
            HideShield();
        }

        private void HideShield()
        {
            if (!_isActive) return;
            _isActive = false;
            _autoHideTimer?.Stop();
            _uiDispatcher.Invoke(() =>
            {
                _viewModel.IsVisible = false;
                ShieldDeactivated?.Invoke(this, EventArgs.Empty);
            });
            var auditService = _serviceProvider.GetService<IAuditService>();
            if (auditService != null)
            {
                auditService.LogInfoAsync("PRIVACY_SHIELD", "DEACTIVATED", "Shield deactivated by user activity.", _currentUserId).ConfigureAwait(false);
            }
        }

        // Allows InactivityTimerService to provide context for audit logs.
        public void SetContext(string? userId, string? sessionId)
        {
            _currentUserId = userId;
        }
    }
}
