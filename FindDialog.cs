using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SearchableControls
{
    /// <summary>
    /// A dialog for the user to search another control or form for specified text
    /// </summary>
    public partial class FindDialog : Component
    {
        private Control parentControl;
        private FindForm findForm;
        private FindFormState formRestoreData;
        private SearchModes searchMode;
        private Regex searchRegularExpression;
        private bool replaceAvailable = false;

        /// <summary>
        /// Record of the parent form
        /// </summary>
        [Browsable(false)]
        [DefaultValue("")]
        public Control ParentControl
        {
            get
            {
                if ((parentControl == null) && DesignMode)
                {
                    IDesignerHost host = (IDesignerHost)GetService(typeof(IDesignerHost));
                    if (host != null)
                    {
                        parentControl = host.RootComponent as Control;
                    }
                }
                return parentControl;
            }
            set
            {
                if (parentControl != value)
                {
                    if (parentControl != null)
                    {
                        parentControl.Leave -= parentControl_Leave;
                    }

                    parentControl = value;

                    if (parentControl != null)
                    {
                        parentControl.Leave += parentControl_Leave;
                    }
                }
            }
        }

        private void parentControl_Leave(object sender, EventArgs e)
        {
            if (findForm != null)
            {
                findForm.Hide();
            }
        }

        public FindDialog()
        {
            InitializeComponent();
        }

        private void findForm_Deactivate(object sender, EventArgs e)
        {
            Deactivate?.Invoke(sender, e);
        }

        public void Show(string defaultText, bool replaceMode)
        {
            if (findForm == null)
            {
                findForm = new FindForm(this, formRestoreData, defaultText, replaceMode, replaceMode || ReplaceAvailable);
                findForm.Deactivate += findForm_Deactivate;
                findForm.FormClosing += findForm_FormClosing;
            }

            findForm.Reshow();

            if (findForm.ReplaceMode != replaceMode)
            {
                findForm.ReplaceMode = replaceMode;
            }
        }

        public void Show(string defaultText) => Show(defaultText, false);
        public void Show(bool replaceMode) => Show(null, replaceMode);
        public void Show() => Show(null, false);

        public bool Visible => findForm != null;

        public void Close()
        {
            findForm?.Close();
        }

        internal bool Search()
        {
            SearchEventArgs eventArgs = new SearchEventArgs(SearchRegularExpression, SearchMode == SearchModes.Ready);
            if (searchRequested == null)
            {
                throw new Exception("No search event supplied");
            }
            searchRequested(this, eventArgs);

            if (eventArgs.Successful)
            {
                SearchMode = SearchModes.SearchAgain;
                return true;
            }

            SearchMode = eventArgs.FirstSearch
                ? SearchModes.SearchFailed
                : SearchModes.SearchFinished;

            return false;
        }

        public bool FindNextIsAvailable()
        {
            return SearchMode == SearchModes.SearchAgain;
        }

        public bool FindNext()
        {
            if (FindNextIsAvailable())
            {
                return Search();
            }
            return false;
        }

        internal enum SearchModes
        {
            NullState,
            Ready,
            SearchAgain,
            SearchFailed,
            SearchFinished
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal SearchModes SearchMode
        {
            get => searchMode;
            set
            {
                if (searchMode != value)
                {
                    searchMode = value;
                    findForm?.ApplySearchMode();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Regex SearchRegularExpression
        {
            get => searchRegularExpression;
            set => searchRegularExpression = value;
        }

        private void findForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (findForm != null)
            {
                formRestoreData = findForm.GetRestoreData();
                findForm.Deactivate -= findForm_Deactivate;
                findForm.FormClosing -= findForm_FormClosing;
                findForm = null;
            }
            ParentControl?.Focus();
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ReplaceAvailable
        {
            get => replaceAvailable;
            set => replaceAvailable = value;
        }

        public event EventHandler Deactivate;

        public event SearchEventHandler SearchRequested
        {
            add { searchRequested += value; }
            remove { searchRequested -= value; }
        }
        private SearchEventHandler searchRequested;

        public event ReplaceEventHandler ReplaceRequested
        {
            add { replaceRequested += value; }
            remove { replaceRequested -= value; }
        }
        private ReplaceEventHandler replaceRequested;

        public event EventHandler CancelReplaceRequested
        {
            add { cancelReplaceRequested += value; }
            remove { cancelReplaceRequested -= value; }
        }
        private EventHandler cancelReplaceRequested;

        internal void Replace(string replaceText)
        {
            ReplaceEventArgs args = new ReplaceEventArgs { ReplaceText = replaceText };

            if (replaceRequested == null)
            {
                throw new Exception("No replace event handler supplied");
            }
            replaceRequested(this, args);
        }

        internal void CancelReplace()
        {
            if (cancelReplaceRequested == null)
            {
                throw new Exception("No replace event handler supplied");
            }
            cancelReplaceRequested(this, EventArgs.Empty);
        }

        public bool Focused => findForm != null && findForm.Focused;
    }
}
