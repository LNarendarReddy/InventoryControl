using DevExpress.XtraEditors;
using System;

namespace NSRetail.ReportForms.Stock.TransactionReports
{
    public partial class ucClosureMode : XtraUserControl
    {
        private LabelControl hint;
        private DateEdit fromDate, toDate;
        private LookUpEdit period;
        private object previousFrom, previousTo, previousPeriod;
        private string transaction;
        private Action clearResults;

        public ucClosureMode()
        {
            InitializeComponent();
        }

        internal bool Running => Equals(mode.EditValue, true);

        internal void Bind(string name, DateEdit from, DateEdit to, LookUpEdit periodicity, LabelControl hintControl, Action clear)
        {
            hint = hintControl;
            transaction = name;
            fromDate = from;
            toDate = to;
            period = periodicity;
            clearResults = clear;
            mode.Properties.Items[0].Description = "Processed " + name;
            mode.Properties.Items[1].Description = "Running " + name;
            UpdateHint();
        }

        private void UpdateHint()
        {
            hint.Text = Running
                ? "Today only. " + transaction + " awaiting day closure."
                : transaction + " processed through day closure in the selected date range.";
        }

        private void ModeChanged(object sender, EventArgs e)
        {
            if (period == null) return;
            if (Running)
            {
                previousFrom = fromDate.EditValue;
                previousTo = toDate.EditValue;
                previousPeriod = period.EditValue;
                // Monthly and yearly periodicities expand dates in SearchCriteriaBase.
                period.EditValue = "Daily";
                fromDate.EditValue = toDate.EditValue = DateTime.Today;
            }
            else
            {
                fromDate.EditValue = previousFrom;
                toDate.EditValue = previousTo;
                period.EditValue = previousPeriod;
            }
            fromDate.Enabled = toDate.Enabled = period.Enabled = !Running;
            UpdateHint();
            clearResults();
        }

        internal bool ValidateDates()
        {
            if (Running)
            {
                fromDate.EditValue = toDate.EditValue = DateTime.Today;
                return true;
            }
            if (fromDate.DateTime.Date <= toDate.DateTime.Date) return true;
            XtraMessageBox.Show("From Date must be on or before To Date.", transaction);
            fromDate.Focus();
            return false;
        }
    }
}
