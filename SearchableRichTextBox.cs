using System;
using System.ComponentModel;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SearchableControls
{
    public partial class SearchableRichTextBox : RichTextBox, ISearchable
    {
        private string textBeforeReplace;
        private string textAfterReplace;
        private bool hideSelectionHooked;
        protected int originalSelectionStart;

        public SearchableRichTextBox()
        {
            InitializeComponent();

            findDialog1.ReplaceAvailable = !ReadOnly;

            undoToolStripMenuItem.Click += undoToolStripMenuItem_Click;
            cutToolStripMenuItem.Click += cutToolStripMenuItem_Click;
            copyToolStripMenuItem.Click += copyToolStripMenuItem_Click;
            pasteToolStripMenuItem.Click += pasteToolStripMenuItem_Click;
            deleteToolStripMenuItem.Click += deleteToolStripMenuItem_Click;
            selectAllToolStripMenuItem.Click += selectAllToolStripMenuItem_Click;
            findToolStripMenuItem.Click += findToolStripMenuItem_Click;
            replaceToolStripMenuItem.Click += replaceToolStripMenuItem_Click;
            fontToolStripMenuItem.Click += fontToolStripMenuItem_Click;
            boldToolStripMenuItem.Click += boldToolStripMenuItem_Click;
            italicsToolStripMenuItem.Click += italicsToolStripMenuItem_Click;
            underlineToolStripMenuItem.Click += underlineToolStripMenuItem_Click;
        }

        /// <summary>
        /// Opens the Find or Find & Replace dialog for this control.
        /// </summary>
        public void OpenFindDialog(bool replaceMode = false)
        {
            if (replaceMode && ReadOnly)
            {
                replaceMode = false;
            }
            NewSearch(replaceMode);
        }

        private void ToggleSelectionFontStyle(FontStyle style)
        {
            Font baseFont = SelectionFont ?? Font;
            if (baseFont == null)
            {
                return;
            }

            SelectionFont = new Font(baseFont, baseFont.Style ^ style);
        }

        protected void SearchableRichTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.A && e.Modifiers == Keys.Control)
            {
                SelectAll();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F && e.Modifiers == Keys.Control)
            {
                NewSearch(false);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.H && e.Modifiers == Keys.Control)
            {
                if (!ReadOnly)
                {
                    NewSearch(true);
                    e.SuppressKeyPress = true;
                }
            }
            else if (e.KeyCode == Keys.F3 && e.Modifiers == Keys.None)
            {
                findDialog1.FindNext();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape && e.Modifiers == Keys.None)
            {
                if (findDialog1.Visible)
                {
                    findDialog1.Close();
                    e.SuppressKeyPress = true;
                }
            }
            else if (e.KeyCode == Keys.B && e.Modifiers == Keys.Control)
            {
                ToggleSelectionFontStyle(FontStyle.Bold);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.I && e.Modifiers == Keys.Control)
            {
                ToggleSelectionFontStyle(FontStyle.Italic);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.U && e.Modifiers == Keys.Control)
            {
                ToggleSelectionFontStyle(FontStyle.Underline);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Z && e.Modifiers == Keys.Control)
            {
                Undo();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Y && e.Modifiers == Keys.Control)
            {
                Redo();
                e.SuppressKeyPress = true;
            }
        }

        private static bool IsWordChar(char p)
        {
            return (p >= 'a' && p <= 'z')
                || (p >= 'A' && p <= 'Z')
                || (p >= '0' && p <= '9')
                || p == '_';
        }

        public new void Undo()
        {
            if (textAfterReplace != null && string.Equals(Rtf, textAfterReplace, StringComparison.Ordinal))
            {
                Rtf = textBeforeReplace;
            }
            else
            {
                base.Undo();
            }
        }

        public new bool CanUndo
        {
            get
            {
                if (textAfterReplace != null && string.Equals(Rtf, textAfterReplace, StringComparison.Ordinal))
                {
                    return true;
                }
                return base.CanUndo;
            }
        }

        public new void Redo()
        {
            if (textBeforeReplace != null && string.Equals(Rtf, textBeforeReplace, StringComparison.Ordinal))
            {
                Rtf = textAfterReplace;
            }
            else
            {
                base.Redo();
            }
        }

        private void NewSearch(bool replaceMode)
        {
            if (findDialog1.ReplaceAvailable)
            {
                textBeforeReplace = Rtf;
            }

            string selected = SelectedText;
            if (selected.Length == 0)
            {
                string currentText = Text;
                int wordStart = SelectionStart;
                while (wordStart > 0 && IsWordChar(currentText[wordStart - 1]))
                {
                    wordStart--;
                }
                int wordEnd = SelectionStart;
                while (wordEnd < currentText.Length && IsWordChar(currentText[wordEnd]))
                {
                    wordEnd++;
                }

                originalSelectionStart = wordEnd;
                findDialog1.Show(currentText.Substring(wordStart, wordEnd - wordStart), replaceMode);
            }
            else if (!selected.Contains("\n"))
            {
                originalSelectionStart = SelectionStart;
                findDialog1.Show(selected, replaceMode);
            }
            else
            {
                originalSelectionStart = SelectionStart;
                findDialog1.Show(replaceMode);
            }
        }

        private void RestoreHideSelection(object sender, EventArgs e)
        {
            if (hideSelectionHooked)
            {
                findDialog1.Deactivate -= RestoreHideSelection;
                hideSelectionHooked = false;
            }
            HideSelection = true;
        }

        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e)
        {
            bool hasSelection = SelectionLength > 0;
            bool editableSelection = !ReadOnly && hasSelection;
            Font currentFont = SelectionFont;

            undoToolStripMenuItem.Enabled = CanUndo;
            cutToolStripMenuItem.Enabled = editableSelection;
            copyToolStripMenuItem.Enabled = hasSelection;
            pasteToolStripMenuItem.Enabled = !ReadOnly;
            deleteToolStripMenuItem.Enabled = editableSelection;
            selectAllToolStripMenuItem.Enabled = SelectionLength < TextLength;
            formatTextToolStripMenuItem.Enabled = editableSelection;
            replaceToolStripMenuItem.Enabled = findDialog1.ReplaceAvailable;
            fontToolStripMenuItem.Enabled = editableSelection;

            boldToolStripMenuItem.Enabled = editableSelection;
            boldToolStripMenuItem.Checked = currentFont != null && currentFont.Bold;
            italicsToolStripMenuItem.Enabled = editableSelection;
            italicsToolStripMenuItem.Checked = currentFont != null && currentFont.Italic;
            underlineToolStripMenuItem.Enabled = editableSelection;
            underlineToolStripMenuItem.Checked = currentFont != null && currentFont.Underline;
        }

        private void undoToolStripMenuItem_Click(object sender, EventArgs e) => Undo();
        private void cutToolStripMenuItem_Click(object sender, EventArgs e) => Cut();
        private void copyToolStripMenuItem_Click(object sender, EventArgs e) => Copy();
        private void pasteToolStripMenuItem_Click(object sender, EventArgs e) => Paste();

        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!ReadOnly && SelectionLength > 0)
            {
                SelectedText = string.Empty;
            }
        }

        private void selectAllToolStripMenuItem_Click(object sender, EventArgs e) => SelectAll();
        private void findToolStripMenuItem_Click(object sender, EventArgs e) => NewSearch(false);
        private void replaceToolStripMenuItem_Click(object sender, EventArgs e) => NewSearch(true);

        private void fontToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (FontDialog dialog = new FontDialog())
            {
                dialog.Font = SelectionFont ?? Font;
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    SelectionFont = dialog.Font;
                }
            }
        }

        private void boldToolStripMenuItem_Click(object sender, EventArgs e) => ToggleSelectionFontStyle(FontStyle.Bold);
        private void italicsToolStripMenuItem_Click(object sender, EventArgs e) => ToggleSelectionFontStyle(FontStyle.Italic);
        private void underlineToolStripMenuItem_Click(object sender, EventArgs e) => ToggleSelectionFontStyle(FontStyle.Underline);

        internal bool SubSearch(Regex regularExpression, string text, int start, int end)
        {
            if (start < 0 || end < start || end > text.Length)
            {
                return false;
            }

            Match match = regularExpression.Match(text, start, end - start);
            if (match.Success)
            {
                if (HideSelection)
                {
                    if (!hideSelectionHooked)
                    {
                        findDialog1.Deactivate += RestoreHideSelection;
                        hideSelectionHooked = true;
                    }
                    HideSelection = false;
                }

                Select(match.Index, match.Length);

                try
                {
                    ScrollToCaret();
                }
                catch (Exception exception)
                {
                    MessageBox.Show(exception.Message);
                }
                return true;
            }

            return false;
        }

        protected void findDialog1_SearchRequested(object sender, SearchEventArgs e)
        {
            string currentText = Text;
            int startSearch;
            int endSearch;

            if (e.FirstSearch)
            {
                startSearch = Math.Min(originalSelectionStart, currentText.Length);
                endSearch = currentText.Length;
            }
            else
            {
                startSearch = Math.Min(SelectionStart + SelectionLength, currentText.Length);
                endSearch = (originalSelectionStart >= startSearch && originalSelectionStart <= currentText.Length)
                    ? originalSelectionStart
                    : currentText.Length;
            }

            bool match = SubSearch(e.SearchRegularExpression, currentText, startSearch, endSearch);

            if (!match && endSearch == currentText.Length)
            {
                int wrapEnd = Math.Min(originalSelectionStart, currentText.Length);
                match = SubSearch(e.SearchRegularExpression, currentText, 0, wrapEnd);

                if (match)
                {
                    e.RestartedFromDocumentTop = true;
                }
            }

            if (match)
            {
                e.Successful = true;
            }
        }

        private void findDialog1_ReplaceRequested(object sender, ReplaceEventArgs e)
        {
            if (originalSelectionStart > SelectionStart)
            {
                originalSelectionStart += e.ReplaceText.Length - SelectionLength;
            }

            SelectedText = e.ReplaceText;

            if (findDialog1.ReplaceAvailable)
            {
                textAfterReplace = Rtf;
            }
        }

        private void SearchableRichTextBox_ReadOnlyChanged(object sender, EventArgs e)
        {
            findDialog1.ReplaceAvailable = !ReadOnly;
            RecreateHandle();
        }

        #region ISearchable Members

        public FindDialog FindDialog => findDialog1;

        #endregion

        private void findDialog1_CancelReplaceRequested(object sender, EventArgs e)
        {
            if (textAfterReplace != null && string.Equals(Rtf, textAfterReplace, StringComparison.Ordinal))
            {
                Rtf = textBeforeReplace;
            }
        }
    }
}
