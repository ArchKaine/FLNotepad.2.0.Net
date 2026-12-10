using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SearchableControls
{
    internal sealed class FindFormState
    {
        public Rectangle Bounds { get; set; }
        public bool IgnoreCase { get; set; }
        public int SearchTypeIndex { get; set; }
        public string SearchText { get; set; }
        public List<string> SearchHistory { get; } = new List<string>();
        public string ReplaceText { get; set; }
        public List<string> ReplaceHistory { get; } = new List<string>();
        public bool ReplaceMode { get; set; }
    }

    /// <summary>
    /// A dialog to find a user-supplied text string
    /// </summary>
    internal partial class FindForm : Form
    {
        protected FindDialog findDialog;
        private int numberFindAllReplaces = 0;
        private Regex searchRegularExpression;

        public FindForm(FindDialog _findDialog, FindFormState restoreData, string defaultText, bool replaceMode, bool offerReplace)
        {
            findDialog = _findDialog;

            Owner = findDialog.ParentControl.FindForm();
            InitializeComponent();

            findDialog.SearchMode = FindDialog.SearchModes.Ready;
            replaceModeCheckBox.Visible = offerReplace;

            foreach (SearchType searchType in Enum.GetValues(typeof(SearchType)))
            {
                string name = searchType.ToString();
                searchTypeComboBox.Items.Add(name[0] + Regex.Replace(name.Substring(1), @"(\B[A-Z])", " $1").ToLower());
            }

            searchTypeComboBox.SelectedIndex = 0;
            if (restoreData == null)
            {
                replaceModeCheckBox.Checked = replaceMode;

                Control parentControl = findDialog.ParentControl;
                Rectangle screenBounds = Screen.GetWorkingArea(this);
                Rectangle bounds = new Rectangle(parentControl.PointToScreen(new Point(parentControl.Width - Width, -Height)), Size);

                Rectangle intersection = Rectangle.Intersect(screenBounds, bounds);
                if (!intersection.Equals(bounds))
                {
                    bounds = new Rectangle(parentControl.PointToScreen(new Point(parentControl.Width - Width, parentControl.Height)), Size);
                }

                Bounds = bounds;
            }
            else
            {
                ApplyRestoreData(restoreData);
                replaceModeCheckBox.Checked = replaceMode;
            }

            ApplySearchMode();

            if (defaultText != null)
            {
                searchHistoryComboBox.Text = defaultText;
            }

            Reshow();
        }

        private void searchButton_Click(object sender, EventArgs e)
        {
            if (searchHistoryComboBox.Items.Count == 0 || !searchHistoryComboBox.Text.Equals(searchHistoryComboBox.Items[searchHistoryComboBox.Items.Count - 1]))
            {
                searchHistoryComboBox.Items.Add(searchHistoryComboBox.Text);
            }

            SearchPressed();
        }

        private void replaceButton_Click(object sender, EventArgs e)
        {
            if (replaceHistoryComboBox.Items.Count == 0 || !replaceHistoryComboBox.Text.Equals(replaceHistoryComboBox.Items[replaceHistoryComboBox.Items.Count - 1]))
            {
                replaceHistoryComboBox.Items.Add(replaceHistoryComboBox.Text);
            }

            switch (findDialog.SearchMode)
            {
                case FindDialog.SearchModes.SearchFailed:
                case FindDialog.SearchModes.Ready:
                    SearchPressed();
                    break;
                case FindDialog.SearchModes.SearchAgain:
                case FindDialog.SearchModes.SearchFinished:
                    findDialog.Replace(replaceHistoryComboBox.Text);
                    cancelButton.Enabled = true;
                    SearchPressed();
                    break;
            }
        }

        private void replaceAllButton_Click(object sender, EventArgs e)
        {
            if (findDialog.SearchMode == FindDialog.SearchModes.Ready)
            {
                SearchPressed();
            }

            while (findDialog.SearchMode == FindDialog.SearchModes.SearchAgain)
            {
                findDialog.Replace(replaceHistoryComboBox.Text);
                numberFindAllReplaces++;
                findDialog.Search();
            }

            if (findDialog.SearchMode == FindDialog.SearchModes.SearchFinished)
            {
                findDialog.Replace(replaceHistoryComboBox.Text);
                numberFindAllReplaces++;
            }

            if (numberFindAllReplaces > 0)
            {
                new InfoForm(numberFindAllReplaces + " occurrence(s) replaced", Owner).ShowDialog();
                numberFindAllReplaces = 0;
            }

            cancelButton.Enabled = true;
        }

        private void cancelButton_Click(object sender, EventArgs e)
        {
            findDialog.CancelReplace();
            cancelButton.Enabled = false;
        }

        private void searchHistoryComboBox_TextChanged(object sender, EventArgs e)
        {
            findDialog.SearchMode = FindDialog.SearchModes.Ready;

            bool hasText = searchHistoryComboBox.Text.Length > 0;
            searchButton.Enabled = hasText;
            replaceButton.Enabled = hasText;
            replaceAllButton.Enabled = hasText;
        }

        private void searchTypeComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            findDialog.SearchMode = FindDialog.SearchModes.Ready;
        }

        private void ignoreCaseCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            findDialog.SearchMode = FindDialog.SearchModes.Ready;
        }

        private void FindDialog_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F && e.Modifiers == Keys.Control)
            {
                if (replaceModeCheckBox.Checked)
                {
                    replaceModeCheckBox.Checked = false;
                }
                else
                {
                    searchHistoryComboBox.SelectAll();
                    findDialog.SearchMode = FindDialog.SearchModes.Ready;
                }
                e.SuppressKeyPress = true;
            }
            if (e.KeyCode == Keys.H && e.Modifiers == Keys.Control)
            {
                if (replaceModeCheckBox.Visible && !replaceModeCheckBox.Checked)
                {
                    replaceModeCheckBox.Checked = true;
                }
                else
                {
                    searchHistoryComboBox.SelectAll();
                    findDialog.SearchMode = FindDialog.SearchModes.Ready;
                }
                e.SuppressKeyPress = true;
            }
            if (e.KeyCode == Keys.A && e.Modifiers == Keys.Control)
            {
                searchHistoryComboBox.SelectAll();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F3 && e.Modifiers == Keys.None)
            {
                SearchPressed();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.SuppressKeyPress = true;
            }
        }

        protected void SearchPressed()
        {
            if (!searchButton.Enabled)
            {
                return;
            }

            RegexOptions options = ignoreCaseCheckBox.Checked ? RegexOptions.IgnoreCase : RegexOptions.None;
            string text;

            switch ((SearchType)searchTypeComboBox.SelectedIndex)
            {
                case SearchType.Wildcards:
                    text = Regex.Escape(searchHistoryComboBox.Text).Replace(@"\*", ".*").Replace(@"\?", ".");
                    break;
                case SearchType.RegularExpression:
                    text = searchHistoryComboBox.Text;
                    break;
                case SearchType.PlainTextSearch:
                default:
                    text = Regex.Escape(searchHistoryComboBox.Text);
                    break;
            }

            Regex regex = null;
            try
            {
                regex = new Regex(text, options);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, "Regular expression error");
            }

            if (regex != null)
            {
                findDialog.SearchRegularExpression = regex;
                findDialog.Search();
                searchHistoryComboBox.SelectAll();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Regex SearchRegularExpression
        {
            get => searchRegularExpression;
            set => searchRegularExpression = value;
        }

        public void Reshow()
        {
            Show();
            BringToFront();
            searchHistoryComboBox.SelectAll();
            searchHistoryComboBox.Focus();
            findDialog.SearchMode = FindDialog.SearchModes.Ready;
        }

        public bool FindNextIsAvailable()
        {
            return searchButton.Enabled;
        }

        private enum SearchType
        {
            PlainTextSearch,
            Wildcards,
            RegularExpression
        }

        internal void ApplySearchMode()
        {
            switch (findDialog.SearchMode)
            {
                case FindDialog.SearchModes.Ready:
                    searchButton.Text = "&Search";
                    searchButton.Enabled = searchHistoryComboBox.Text.Length > 0;
                    return;

                case FindDialog.SearchModes.SearchAgain:
                    searchButton.Text = "Search &Again";
                    return;

                case FindDialog.SearchModes.SearchFailed:
                    searchButton.Text = "Not found";
                    searchButton.Enabled = false;
                    new InfoForm("Search text was not found", Owner).ShowDialog();
                    findDialog.SearchMode = FindDialog.SearchModes.Ready;
                    return;

                case FindDialog.SearchModes.SearchFinished:
                    searchButton.Text = "Not found";
                    searchButton.Enabled = false;
                    if (numberFindAllReplaces == 0)
                    {
                        new InfoForm("Finished searching document", Owner).ShowDialog();
                    }
                    findDialog.SearchMode = FindDialog.SearchModes.Ready;
                    return;
            }
        }

        internal FindFormState GetRestoreData()
        {
            FindFormState state = new FindFormState
            {
                Bounds = Bounds,
                IgnoreCase = ignoreCaseCheckBox.Checked,
                SearchTypeIndex = searchTypeComboBox.SelectedIndex,
                SearchText = searchHistoryComboBox.Text,
                ReplaceText = replaceHistoryComboBox.Text,
                ReplaceMode = replaceModeCheckBox.Checked
            };

            foreach (object item in searchHistoryComboBox.Items)
            {
                state.SearchHistory.Add(item?.ToString() ?? string.Empty);
            }

            foreach (object item in replaceHistoryComboBox.Items)
            {
                state.ReplaceHistory.Add(item?.ToString() ?? string.Empty);
            }

            return state;
        }

        private void ApplyRestoreData(FindFormState state)
        {
            Bounds = state.Bounds;
            ignoreCaseCheckBox.Checked = state.IgnoreCase;
            if (state.SearchTypeIndex >= 0 && state.SearchTypeIndex < searchTypeComboBox.Items.Count)
            {
                searchTypeComboBox.SelectedIndex = state.SearchTypeIndex;
            }
            searchHistoryComboBox.Text = state.SearchText ?? string.Empty;
            searchHistoryComboBox.Items.Clear();
            foreach (string item in state.SearchHistory)
            {
                searchHistoryComboBox.Items.Add(item);
            }

            replaceHistoryComboBox.Text = state.ReplaceText ?? string.Empty;
            replaceHistoryComboBox.Items.Clear();
            foreach (string item in state.ReplaceHistory)
            {
                replaceHistoryComboBox.Items.Add(item);
            }

            replaceModeCheckBox.Checked = state.ReplaceMode;
        }

        private void replaceModeCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SetAppearanceFromReplaceMode();
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal bool ReplaceMode
        {
            get => replaceModeCheckBox.Checked;
            set => replaceModeCheckBox.Checked = value;
        }

        private void SetAppearanceFromReplaceMode()
        {
            if (replaceModeCheckBox.Checked)
            {
                searchButton.Location = new Point(searchButton.Location.X, 24);
                searchHistoryComboBox.Size = new Size(ClientSize.Width - 96, searchHistoryComboBox.Height);
                label2.Visible = true;
                replaceHistoryComboBox.Visible = true;
                replaceButton.Visible = true;
                replaceAllButton.Visible = true;
                cancelButton.Visible = true;
                MaximumSize = new Size(MaximumSize.Width, int.MaxValue);
                ClientSize = new Size(ClientSize.Width, 130);
                MinimumSize = new Size(MinimumSize.Width, Size.Height);
                MaximumSize = new Size(MaximumSize.Width, Size.Height);
                Text = "Find and Replace Text";
            }
            else
            {
                searchButton.Location = new Point(searchButton.Location.X, 54);
                searchHistoryComboBox.Size = new Size(ClientSize.Width - 12, searchHistoryComboBox.Height);
                label2.Visible = false;
                replaceHistoryComboBox.Visible = false;
                replaceButton.Visible = false;
                replaceAllButton.Visible = false;
                cancelButton.Visible = false;
                MinimumSize = new Size(MinimumSize.Width, 0);
                ClientSize = new Size(ClientSize.Width, 84);
                MinimumSize = new Size(MinimumSize.Width, Size.Height);
                MaximumSize = new Size(MaximumSize.Width, Size.Height);
                Text = "Find Text";
            }
        }
    }
}
