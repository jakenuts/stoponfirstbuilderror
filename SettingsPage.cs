/*
 * Stop On First Build Error - Visual Studio 2026 Extension
 *
 * Based on StopOnFirstBuildError by Einar Egilsson
 * Original: https://github.com/einaregilsson/StopOnFirstBuildError
 *
 * Original License: GNU General Public License v3.0
 * Copyright (C) 2011 Einar Egilsson
 */

using System;
using System.ComponentModel;
using Microsoft.VisualStudio.Shell;

namespace StopOnFirstBuildError
{
    public class SettingsPage : DialogPage
    {
        private bool _enabled = true;
        private bool _showErrorList = true;

        public event EventHandler EnabledChanged;
        public event EventHandler ShowErrorListChanged;

        [Category("Settings")]
        [DisplayName("Enabled")]
        [Description("When enabled, stops the build immediately when the first project fails to build.")]
        [DefaultValue(true)]
        public bool Enabled
        {
            get => _enabled;
            set
            {
                var changed = _enabled != value;
                _enabled = value;
                if (changed)
                    EnabledChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Settings")]
        [DisplayName("Show Error List")]
        [Description("When enabled, automatically shows the Error List window after the build is stopped.")]
        [DefaultValue(true)]
        public bool ShowErrorList
        {
            get => _showErrorList;
            set
            {
                var changed = _showErrorList != value;
                _showErrorList = value;
                if (changed)
                    ShowErrorListChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
