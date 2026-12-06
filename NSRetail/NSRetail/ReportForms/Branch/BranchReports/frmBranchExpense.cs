using DataAccess;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraSplashScreen;
using Entity;
using NSRetail.Login;
using NSRetail.Utilities;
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

namespace NSRetail.ReportForms.Branch.BranchReports
{
    public partial class frmBranchExpense : DevExpress.XtraEditors.XtraForm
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
            dtpExpenseDate.EditValue = _branchExpense.CreatedDate;
            Text += $" : {_branchExpense.Branch}";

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
                    XtraMessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
        /// (config and old-image fallback) stay on the UI thread.
        /// </remarks>
        public static object GetExpenseImage(object branchExpenseID, object expenseImagePath)
        {
            object returnImage = null;
            Exception error = null;

            try
            {
                SplashScreenManager.ShowForm(ActiveForm, typeof(frmProgress), true, true, false);
                SplashScreenManager.Default?.SetWaitFormDescription("Downloading image...");

                string path = expenseImagePath == null || expenseImagePath == DBNull.Value ? null : Convert.ToString(expenseImagePath);

                if (!string.IsNullOrWhiteSpace(path))
                {
                    // Load the Dropbox config here (cached after the first call) so the worker thread never touches the DB
                    DropBoxRepository.GetDropboxOptions();
                    returnImage = Task.Run(() => DropBoxRepository.DownloadExpenseImageAsync(path)).GetAwaiter().GetResult();
                }
                else if (!string.IsNullOrEmpty(branchExpenseID?.ToString()))
                {
                    returnImage = new POSRepository().GetBranchExpenseImage(branchExpenseID);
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
            if (error != null)
                XtraMessageBox.Show(error.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            return returnImage == DBNull.Value ? null : returnImage;
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (!dxValidationProvider1.Validate()) return;

            if (cmbExpenseType.Text.ToLower().Equals("others") && string.IsNullOrEmpty(txtDescription.Text.Trim()))
            {
                XtraMessageBox.Show("Description cannot be empty", "Error", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                txtDescription.Focus();
                return;
            }

            if (!double.TryParse(txtAmount.EditValue?.ToString(), out double amount) || amount <= 0)
            {
                XtraMessageBox.Show("Amount should be greater than zero", "Error", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                txtAmount.Focus();
                return;
            }

            _branchExpense.Description = txtDescription.EditValue;
            _branchExpense.Amount = txtAmount.EditValue;
            _branchExpense.BranchExpenseTypeID = cmbExpenseType.EditValue;
            _branchExpense.UserID = Utility.UserID;
            _branchExpense.CreatedDate = dtpExpenseDate.EditValue;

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
                    DateTime expenseDate = dtpExpenseDate.EditValue is DateTime selectedDate ? selectedDate : DateTime.Now;

                    SplashScreenManager.ShowForm(this, typeof(frmProgress), true, true, false);
                    try
                    {
                        _branchExpense.ExpenseImagePath = await DropBoxRepository.UploadExpenseImageAsync(
                            image, _branchExpense.BranchID, expenseDate);
                    }
                    finally
                    {
                        if (SplashScreenManager.Default?.IsSplashFormVisible == true)
                            SplashScreenManager.CloseForm(false);
                    }
                }

                new ReportRepository().SaveBranchExpense(_branchExpense);
                XtraMessageBox.Show("Branch expense saved successfully", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
