using System.Collections.Generic;
using System.Windows.Forms;

namespace NSRetail.ReportForms
{
    public partial class frmIncludeExclude : DevExpress.XtraEditors.XtraForm
    {
        private readonly Control modeControl;
        private readonly Control modeParent;
        private readonly DockStyle modeDock;
        private readonly bool modeVisible;

        public frmIncludeExclude(List<IncludeSettings> includeSettings, Control reportMode = null)
        {
            InitializeComponent();
            modeControl = reportMode;
            modePanel.Visible = reportMode != null;
            if (reportMode != null)
            {
                modeParent = reportMode.Parent;
                modeDock = reportMode.Dock;
                modeVisible = reportMode.Visible;
                modePanel.Controls.Add(reportMode);
                reportMode.Dock = DockStyle.Fill;
                reportMode.Visible = true;
            }
            else
                Height -= modePanel.Height;
            gcIncExc.DataSource = includeSettings;
            gvIncExc.FocusedRowHandle = 0;
            gvIncExc.FocusedColumn = gcInclude;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (modeControl != null)
            {
                modePanel.Controls.Remove(modeControl);
                modeParent?.Controls.Add(modeControl);
                modeControl.Dock = modeDock;
                modeControl.Visible = modeVisible;
            }
            base.OnFormClosed(e);
        }

        private void gvIncExc_KeyPress(object sender, System.Windows.Forms.KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                gvIncExc.MoveNext();
            }
            else if (e.KeyChar == (char)Keys.Escape)
            {
                Close();
            }
        }

        private void btnApplyAndSearch_Click(object sender, System.EventArgs e)
        {
            gvIncExc.PostEditor();
            gvIncExc.UpdateCurrentRow();
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    public class IncludeSettings
    {
        public IncludeSettings(string columnName, string parameterName, List<string> relatedColumns, bool included = false)
        {
            ColumnName = columnName;
            ParameterName = parameterName;
            RelatedColumns = relatedColumns;
            Included = included;
        }

        public string ColumnName { get; set; }

        public bool Included { get; set; }

        public string IncludedText => Included ? "Yes" : "No";

        public string ParameterName { get; set; }

        public List<string> RelatedColumns { get; set; }
    }
}
