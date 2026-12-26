using DevExpress.XtraEditors;
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace NSRetail.ReportForms.Branch.POSReports
{
    /// <summary>
    /// Shows the payment gateway request and response of a bill, picked by
    /// payment mode and then by gateway transaction.
    /// Table 0: MOPID, MOPNAME, MOPVALUE
    /// Table 1: MOPID, TRANSACTIONDATAID, AMOUNT, CREATEDDATE, PAYMENTREQUEST, PAYMENTRESPONSE, ADDITIONALCONFIG
    /// </summary>
    public partial class frmGatewayTransactions : XtraForm
    {
        private readonly DataTable dtPaymentModes;
        private readonly DataTable dtTransactions;

        public frmGatewayTransactions(DataSet dsTransactions)
        {
            InitializeComponent();
            dtPaymentModes = dsTransactions.Tables[0];
            dtTransactions = dsTransactions.Tables[1];

            // One payment mode can have several transactions, so show enough to tell them apart
            dtTransactions.Columns.Add("DISPLAYTEXT", typeof(string));
            foreach (DataRow row in dtTransactions.Rows)
            {
                row["DISPLAYTEXT"] = string.Join(" | ", new[] { "TRANSACTIONDATAID", "AMOUNT", "CREATEDDATE" }
                    .Select(x => Convert.ToString(row[x]))
                    .Where(x => !string.IsNullOrEmpty(x)));
            }
        }

        private void frmGatewayTransactions_Load(object sender, EventArgs e)
        {
            ShowTransaction(null);
            cmbTransaction.Enabled = false;
            cmbPaymentMode.Properties.DataSource = dtPaymentModes;
            if (dtPaymentModes.Rows.Count == 1)
                cmbPaymentMode.EditValue = dtPaymentModes.Rows[0]["MOPID"];
        }

        private void cmbPaymentMode_EditValueChanged(object sender, EventArgs e)
        {
            cmbTransaction.EditValue = null;

            object mopID = cmbPaymentMode.EditValue;
            DataRow[] transactions = dtTransactions.AsEnumerable()
                .Where(x => Convert.ToString(x["MOPID"]) == Convert.ToString(mopID))
                .ToArray();

            cmbTransaction.Enabled = transactions.Length > 0;
            cmbTransaction.Properties.NullText = transactions.Length > 0
                ? "Select a transaction" : "No gateway transactions for this payment mode";
            cmbTransaction.Properties.DataSource = transactions.Length > 0 ? transactions.CopyToDataTable() : null;

            if (transactions.Length == 1)
                cmbTransaction.EditValue = transactions[0]["TRANSACTIONDATAID"];
        }

        private void cmbTransaction_EditValueChanged(object sender, EventArgs e)
        {
            object transactionID = cmbTransaction.EditValue;
            ShowTransaction(transactionID == null ? null : dtTransactions.AsEnumerable()
                .FirstOrDefault(x => x["TRANSACTIONDATAID"].Equals(transactionID)));
        }

        private void ShowTransaction(DataRow row)
        {
            jvRequest.ShowJson(row == null ? null : Convert.ToString(row["PAYMENTREQUEST"]));
            jvResponse.ShowJson(row == null ? null : Convert.ToString(row["PAYMENTRESPONSE"]));
            jvConfig.ShowJson(row == null ? null : Convert.ToString(row["ADDITIONALCONFIG"]));
        }

        private void frmGatewayTransactions_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
                this.Close();
        }
    }
}
