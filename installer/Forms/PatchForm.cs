using Droute.Core.Discord;
using Droute.Installer.Classes;
using Droute.Installer.Properties;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Droute.Installer.Forms
{
    public partial class PatchForm : Form
    {
        public enum PatchAction
        {
            Install,
            Uninstall
        }

        public bool IsSuccessful { get; private set; }
        public DiscordBranch SelectedBranch { get; set; } = DiscordBranch.Stable;

        private bool _isWorking = false;
        private readonly PatchAction _action;
        private readonly DiscordInstallation _installation;

        public PatchForm(PatchAction action, DiscordBranch branch, DiscordInstallation installation = null)
        {
            InitializeComponent();

            _action = action;
            _installation = installation;

            this.SelectedBranch = branch;
            this.Text = _action == PatchAction.Install ? Resources.ResourceManager.GetString("PatchInstalling") : Resources.ResourceManager.GetString("PatchRemoving");
        }

        private async void PatchForm_Shown(object sender, EventArgs e)
            => await ExecuteOperation();

        private async Task ExecuteOperation()
        {
            _isWorking = true;

            ClearJournal();
            UpdateProgress(0);

            try
            {
                IsSuccessful = await Task.Run(() =>
                {
                    return _action == PatchAction.Install
                        ? PatchActions.Install(SelectedBranch, WriteJournal, UpdateProgress, _installation)
                        : PatchActions.Uninstall(SelectedBranch, WriteJournal, UpdateProgress, _installation);
                });
            }
            catch (Exception ex)
            {
                WriteJournal(MessageLevel.Error, ex.Message);
                IsSuccessful = false;
            }
            finally
            {
                _isWorking = false;
            }

            if (IsSuccessful)
            {
                this.Text = Resources.ResourceManager.GetString("PatchCompleted");
            }
            else
            {
                this.Text = Resources.ResourceManager.GetString("PatchFailed");
            }
        }

        private void PatchForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isWorking)
                e.Cancel = true;
        }

        private void WriteJournal(MessageLevel level, string content)
        {
            if (journalRichBox.InvokeRequired)
            {
                journalRichBox.Invoke(new Action(() => WriteJournal(level, content)));
                return;
            }

            Color color;
            string tag;
            switch (level)
            {
                case MessageLevel.Error:
                    color = Color.DarkRed;
                    tag = "ERROR";
                    break;
                case MessageLevel.Warning:
                    color = Color.DarkGoldenrod;
                    tag = "WARN";
                    break;
                case MessageLevel.Success:
                    color = Color.DarkGreen;
                    tag = "SUCCESS";
                    break;
                case MessageLevel.Ok:
                    color = Color.DarkGreen;
                    tag = "OK";
                    break;
                case MessageLevel.Stage:
                    color = Color.DarkOrchid;
                    tag = "STAGE";
                    break;
                case MessageLevel.Info:
                    color = Color.SteelBlue;
                    tag = "INFO";
                    break;
                default:
                    color = Color.SteelBlue;
                    tag = "INFO";
                    break;
            }

            journalRichBox.SelectionStart = journalRichBox.TextLength;
            journalRichBox.SelectionLength = 0;
            journalRichBox.SelectionFont = journalRichBox.Font;
            journalRichBox.SelectionColor = Color.DimGray;
            journalRichBox.AppendText($"[{DateTime.Now:HH:mm:ss}] ");

            journalRichBox.SelectionColor = color;

            using (var font = new Font(journalRichBox.Font, FontStyle.Bold))
            {
                journalRichBox.SelectionFont = font;
                journalRichBox.AppendText($"[ {tag} ]");
            }

            journalRichBox.SelectionFont = journalRichBox.Font;
            journalRichBox.AppendText($" {content}{Environment.NewLine}");
            journalRichBox.SelectionColor = journalRichBox.ForeColor;
            journalRichBox.ScrollToCaret();
        }

        public void UpdateProgress(int value)
        {
            if (progressBar.InvokeRequired)
                progressBar.Invoke(new Action(() => progressBar.Value = value));
            else
                progressBar.Value = value;
        }

        private void ClearJournal()
        {
            if (journalRichBox.InvokeRequired)
                journalRichBox.Invoke(new Action(() => journalRichBox.Clear()));
            else
                journalRichBox.Clear();
        }
    }
}
