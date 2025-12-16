/*
 * Stop On First Build Error - Visual Studio 2026 Extension
 *
 * Based on StopOnFirstBuildError by Einar Egilsson
 * Original: https://github.com/einaregilsson/StopOnFirstBuildError
 *
 * This extension is a port of the original work, updated for Visual Studio 2026.
 *
 * Original License: GNU General Public License v3.0
 * Copyright (C) 2011 Einar Egilsson
 * Contributors: Einar Egilsson, Steven Thuriot
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program. If not, see <http://www.gnu.org/licenses/>.
 */

using System;
using System.ComponentModel.Design;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace StopOnFirstBuildError
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("#110", "#112", "1.0", IconResourceID = 400)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [Guid(PackageGuidString)]
    [ProvideAutoLoad(UIContextGuids80.SolutionHasMultipleProjects, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideOptionPage(typeof(SettingsPage), "Stop On First Build Error", "Settings", 0, 0, true)]
    public sealed class StopOnFirstBuildErrorPackage : AsyncPackage, IVsSelectionEvents
    {
        public const string PackageGuidString = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";

        private const string CancelBuildCommand = "Build.Cancel";
        private const string ViewErrorListCommand = "View.ErrorList";
        private const string ToggleEnabledCommandGuid = "b2c3d4e5-f6a7-8901-bcde-f12345678901";
        private const string BuildPaneGuid = "{1BD8A850-02D1-11D1-BEE7-00A0C913D1F8}";
        private const uint ToggleEnabledCommandId = 0x100;
        private const string ToggleShowErrorListCommandGuid = "c3d4e5f6-a7b8-9012-cdef-123456789012";
        private const uint ToggleShowErrorListCommandId = 0x101;

        private BuildEvents _buildEvents;
        private DTE2 _dte;
        private MenuCommand _menuItem;
        private MenuCommand _showErrorListMenuItem;
        private uint _selectionEventsCookie;
        private IVsMonitorSelection _selectionMonitor;
        private uint _solutionHasMultipleProjectsCookie;
        private bool _canExecute;
        private SettingsPage _settings;
        private CommandEvents _buildCancel;

        public bool Active { get; set; }

        public bool Enabled
        {
            get => Settings.Enabled;
            set => Settings.Enabled = value;
        }

        public bool ShowErrorList
        {
            get => Settings.ShowErrorList;
            set => Settings.ShowErrorList = value;
        }

        private SettingsPage Settings
        {
            get
            {
                if (_settings == null)
                {
                    _settings = (SettingsPage)GetDialogPage(typeof(SettingsPage));
                    _settings.EnabledChanged += (sender, args) =>
                    {
                        if (_menuItem != null)
                            _menuItem.Checked = _settings.Enabled;
                    };

                    _settings.ShowErrorListChanged += (sender, args) =>
                    {
                        if (_showErrorListMenuItem != null)
                            _showErrorListMenuItem.Checked = _settings.ShowErrorList;
                    };
                }
                return _settings;
            }
        }

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await base.InitializeAsync(cancellationToken, progress);
            _dte = (DTE2)await GetServiceAsync(typeof(DTE));
            Active = true;

            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            _buildEvents = _dte.Events.BuildEvents;
            const string VSStd97CmdIDGuid = "{5efc7975-14bc-11cf-9b2b-00aa00573819}";
            _buildCancel = _dte.Events.get_CommandEvents(VSStd97CmdIDGuid, (int)VSConstants.VSStd97CmdID.CancelBuild);
            _buildCancel.BeforeExecute += BuildCancel_BeforeExecute;

            // Since Visual Studio has parallel builds, we only want to cancel the build process once
            _buildEvents.OnBuildBegin += (scope, action) => { _canExecute = true; };
            _buildEvents.OnBuildDone += (scope, action) => { _canExecute = false; };
            _buildEvents.OnBuildProjConfigDone += OnProjectBuildFinished;

            _selectionMonitor = (IVsMonitorSelection)GetGlobalService(typeof(SVsShellMonitorSelection));
            var solutionHasMultipleProjects = VSConstants.UICONTEXT.SolutionHasMultipleProjects_guid;
            _selectionMonitor.GetCmdUIContextCookie(ref solutionHasMultipleProjects, out _solutionHasMultipleProjectsCookie);
            _selectionMonitor.AdviseSelectionEvents(this, out _selectionEventsCookie);

            await InitializeMenuItemAsync();
        }

        private void BuildCancel_BeforeExecute(string Guid, int ID, object CustomIn, object CustomOut, ref bool CancelDefault)
        {
            if (Active && Enabled)
            {
                // Ensure that we only execute Build.Cancel once since executing it multiple times
                // sometimes causes VS to hang when running a parallel build
                if (_canExecute)
                {
                    _canExecute = false;
                }
                else
                {
                    CancelDefault = true;
                }
            }
        }

        private async Task InitializeMenuItemAsync()
        {
            var mcs = await GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            if (mcs == null) return;

            _menuItem = new MenuCommand(ToggleEnabled, new CommandID(new Guid(ToggleEnabledCommandGuid), (int)ToggleEnabledCommandId))
            {
                Checked = Enabled,
                Visible = true,
            };
            mcs.AddCommand(_menuItem);

            _showErrorListMenuItem = new MenuCommand(ToggleShowErrorList, new CommandID(new Guid(ToggleShowErrorListCommandGuid), (int)ToggleShowErrorListCommandId))
            {
                Checked = ShowErrorList,
                Visible = true
            };
            mcs.AddCommand(_showErrorListMenuItem);
        }

        private void OnProjectBuildFinished(string project, string projectConfig, string platform, string solutionConfig, bool success)
        {
            if (!_canExecute || success || !Enabled || !Active) return;

            ThreadHelper.ThrowIfNotOnUIThread();

            _dte.ExecuteCommand(CancelBuildCommand);

            var pane = _dte.ToolWindows.OutputWindow.OutputWindowPanes
                .Cast<OutputWindowPane>()
                .FirstOrDefault(x => x.Guid == BuildPaneGuid);

            if (pane != null)
            {
                var path = Path.GetFileNameWithoutExtension(project);
                var message = $"StopOnFirstBuildError: Build cancelled because project \"{path}\" failed to build.{Environment.NewLine}";
                pane.OutputString(message);
            }

            if (ShowErrorList)
                _dte.ExecuteCommand(ViewErrorListCommand);
        }

        private void ToggleEnabled(object sender, EventArgs e)
        {
            Enabled = _menuItem.Checked = !_menuItem.Checked;
        }

        private void ToggleShowErrorList(object sender, EventArgs e)
        {
            ShowErrorList = _showErrorListMenuItem.Checked = !_showErrorListMenuItem.Checked;
        }

        #region IVsSelectionEvents Members

        public int OnCmdUIContextChanged(uint dwCmdUICookie, int fActive)
        {
            if (_solutionHasMultipleProjectsCookie == dwCmdUICookie)
            {
                _menuItem.Visible = Active = fActive != 0;
            }
            return VSConstants.S_OK;
        }

        public int OnElementValueChanged(uint elementid, object varValueOld, object varValueNew)
        {
            return VSConstants.S_OK;
        }

        public int OnSelectionChanged(IVsHierarchy pHierOld, uint itemidOld, IVsMultiItemSelect pMISOld,
            ISelectionContainer pSCOld, IVsHierarchy pHierNew, uint itemidNew,
            IVsMultiItemSelect pMISNew, ISelectionContainer pSCNew)
        {
            return VSConstants.S_OK;
        }

        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                _selectionMonitor?.UnadviseSelectionEvents(_selectionEventsCookie);
            }
            base.Dispose(disposing);
        }
    }
}
