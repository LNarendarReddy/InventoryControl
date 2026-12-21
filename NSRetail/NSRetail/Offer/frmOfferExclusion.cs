using DataAccess;
using DevExpress.XtraEditors;
using NSRetail.Utilities;
using System;
using System.Data;
using System.Windows.Forms;

namespace NSRetail
{
    public partial class frmOfferExclusion : XtraForm
    {
        private readonly object offerId;
        private readonly OfferRepository repository = new OfferRepository();

        public frmOfferExclusion(object offerName, object offerId)
        {
            InitializeComponent();
            Text = "Offer Exclusion - " + offerName;
            this.offerId = offerId;
            gcItems.DataSource = repository.GetOfferExclusion(offerId);
        }

        private void frmOfferExclusion_Load(object sender, EventArgs e)
        {
            cmbItemCode.Properties.DataSource = Utility.GetItemCodeList();
            cmbItemCode.Properties.ValueMember = "ITEMCODEID";
            cmbItemCode.Properties.DisplayMember = "ITEMCODE";

            gluCategory.Properties.DataSource = Utility.GetCategoryListExceptAll();
            gluCategory.Properties.DisplayMember = "CATEGORYNAME";
            gluCategory.Properties.ValueMember = "CATEGORYID";
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            AddExclusion(cmbItemCode, false);
        }

        private void btnAddCategory_Click(object sender, EventArgs e)
        {
            AddExclusion(gluCategory, true);
        }

        private void AddExclusion(BaseEdit selector, bool isCategory)
        {
            if (selector.EditValue == null || selector.EditValue == DBNull.Value)
                return;

            try
            {
                int id = Convert.ToInt32(selector.EditValue);
                string type = isCategory ? "CATEGORY" : "ITEM";
                var items = (DataTable)gcItems.DataSource;
                foreach (DataRow row in items.Rows)
                {
                    if (row.RowState == DataRowState.Deleted || !Equals(row["EXCLUSIONID"], id)
                        || !Equals(row["EXCLUSIONTYPE"], type))
                        continue;

                    XtraMessageBox.Show(isCategory ? "Category already excluded." : "Item already excluded.");
                    selector.EditValue = null;
                    selector.Focus();
                    return;
                }

                int savedId = repository.SaveOfferExclusion(offerId, id, Utility.UserID, isCategory);
                gcItems.DataSource = repository.GetOfferExclusion(offerId);
                gvItems.FocusedRowHandle = gvItems.LocateByValue("OFFEREXCLUSIONID", savedId);
                selector.EditValue = null;
                selector.Focus();
            }
            catch (Exception ex)
            {
                ErrorManagement.ErrorMgmt.ShowError(ex);
            }
        }

        private void btnDelete_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            if (gvItems.FocusedRowHandle < 0 ||
                XtraMessageBox.Show("Are you sure to delete?", "Delete Confirmation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) != DialogResult.Yes)
                return;
            try
            {
                if (gvItems.FocusedRowHandle < 0) return;
                repository.DeleteOfferExclusion(gvItems.GetFocusedRowCellValue("OFFEREXCLUSIONID"), Utility.UserID);
                gvItems.DeleteRow(gvItems.FocusedRowHandle);
            }
            catch (Exception ex)
            {
                ErrorManagement.ErrorMgmt.ShowError(ex);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && !cmbItemCode.IsPopupOpen && !gluCategory.IsPopupOpen)
            {
                Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
