using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using NSRetailPOS.Data;
using NSRetailPOS.Entity;
using NSRetailPOS.UI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NSRetailPOS.Operations.Branch
{
    public partial class frmBranchExpense : XtraForm
    {
        BranchExpense _branchExpense;
        byte[] _originalImage;

        public frmBranchExpense(BranchExpense branchExpense)
        {
            InitializeComponent();
            _branchExpense = branchExpense;
        }

        private void frmBranchExpense_Load(object sender, EventArgs e)
        {
            txtDescription.EditValue = _branchExpense.Description;
            txtAmount.EditValue = _branchExpense.Amount;
            cmbExpenseType.EditValue = _branchExpense.BranchExpenseTypeID;

            cmbExpenseType.Properties.DataSource = new ReportRepository().GetReportData("USP_R_BRANCHEXPENSETYPE");
            cmbExpenseType.Properties.DisplayMember = "BRANCHEXPENSETYPENAME";
            cmbExpenseType.Properties.ValueMember = "BRANCHEXPENSETYPEID";

            if (!string.IsNullOrEmpty(_branchExpense.BranchExpenseID?.ToString()))
            {
                btnSave.Enabled = false;
                Cursor = Cursors.WaitCursor;

                try
                {
                    _branchExpense.BillImage = GetExpenseImage(_branchExpense.BranchExpenseID, _branchExpense.ExpenseImagePath);
                }
                catch (Exception ex)
                {
                    Utility.ShowError(ex);
                }
                finally
                {
                    Cursor = Cursors.Default;
                    btnSave.Enabled = true;
                }
            }

            _originalImage = GetImageBytes(_branchExpense.BillImage);
            picBillImage.EditValue = _branchExpense.BillImage;
        }

        /// <summary>
        /// Loads the bill image from Dropbox when the expense has an image path,
        /// otherwise falls back to the image stored in the database (old rows).
        /// </summary>
        /// <remarks>
        /// Synchronous on purpose: it is called from the Load event. Only the Dropbox download runs on a
        /// worker thread (Task.Run), so blocking on it cannot deadlock the UI thread. The database calls
        /// (config and old-image fallback) stay on the UI thread because SqlWHconn is a shared connection.
        /// </remarks>
        public static object GetExpenseImage(object branchExpenseID, object expenseImagePath)
        {
            object returnImage = null;
            Exception error = null;

            try
            {
                SplashScreenManager.ShowForm(ActiveForm, typeof(frmWaitForm), true, true, false);
                Utility.ReportText(true, "Downloading image...");

                string path = expenseImagePath == null || expenseImagePath == DBNull.Value ? null : Convert.ToString(expenseImagePath);

                if (!string.IsNullOrWhiteSpace(path))
                {
                    // Load the Dropbox config here (cached after the first call) so the worker thread never touches the DB
                    DropboxRepository.GetDropboxOptions();
                    returnImage = Task.Run(() => DropboxRepository.DownloadExpenseImageAsync(path)).GetAwaiter().GetResult();
                }
                else if (!string.IsNullOrEmpty(branchExpenseID?.ToString()))
                {
                    returnImage = new OperationsRepository().GetBranchExpenseImage(branchExpenseID);
                }
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                if (SplashScreenManager.Default?.IsSplashFormVisible == true)
                    SplashScreenManager.CloseForm(false);
            }

            // Show the error only after the wait form is closed so it is not hidden behind it
            if (error != null) Utility.ShowError(error);

            return returnImage == DBNull.Value ? null : returnImage;
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if(!dxValidationProvider1.Validate()) return;

            if (cmbExpenseType.Text.ToLower().Equals("others") && string.IsNullOrEmpty(txtDescription.Text.Trim()))
            {
                Utility.ShowErrorMessage("Description cannot be empty");
                txtDescription.Focus();
                return;
            }

            if (!double.TryParse(txtAmount.EditValue?.ToString(), out double amount) || amount <= 0)
            {
                Utility.ShowErrorMessage("Amount should be greater than zero");
                txtAmount.Focus();
                return;
            }

            _branchExpense.Description = txtDescription.EditValue;
            _branchExpense.Amount = txtAmount.EditValue;
            _branchExpense.BranchExpenseTypeID = cmbExpenseType.EditValue;

            btnSave.Enabled = false;
            Cursor = Cursors.WaitCursor;

            try
            {
                byte[] image = GetImageBytes(picBillImage.EditValue);

                if (image == null)
                {
                    // Image removed or never attached
                    _branchExpense.ExpenseImagePath = null;
                }
                else if (!IsSameImage(image, _originalImage) || string.IsNullOrWhiteSpace(Convert.ToString(_branchExpense.ExpenseImagePath)))
                {
                    // New/changed image, or an old row whose image still lives in the DB -> move it to Dropbox
                    DateTime expenseDate = _branchExpense.CreatedDate is DateTime createdDate ? createdDate : DateTime.Now;

                    SplashScreenManager.ShowForm(this, typeof(frmWaitForm), true, true, false);
                    try
                    {
                        _branchExpense.ExpenseImagePath = await DropboxRepository.UploadExpenseImageAsync(
                            image, Utility.branchInfo.BranchID, expenseDate, isOverlayShown: true);
                    }
                    finally
                    {
                        if (SplashScreenManager.Default?.IsSplashFormVisible == true)
                            SplashScreenManager.CloseForm(false);
                    }
                }

                new OperationsRepository().SaveBranchExpense(_branchExpense);
                XtraMessageBox.Show("Branch expense saved successfully", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                Utility.ShowError(ex);
            }
            finally
            {
                Cursor = Cursors.Default;
                if (!IsDisposed) btnSave.Enabled = true;
            }
        }

        private static byte[] GetImageBytes(object value)
        {
            if (value == null || value == DBNull.Value) return null;

            if (value is byte[] bytes) return bytes.Length == 0 ? null : bytes;

            if (value is Image img)
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    ImageFormat format = img.RawFormat.Equals(ImageFormat.MemoryBmp) ? ImageFormat.Png : img.RawFormat;
                    img.Save(ms, format);
                    return ms.ToArray();
                }
            }

            return null;
        }

        private static bool IsSameImage(byte[] first, byte[] second)
        {
            if (first == null || second == null) return first == second;
            return first.Length == second.Length && first.SequenceEqual(second);
        }
    }
}
