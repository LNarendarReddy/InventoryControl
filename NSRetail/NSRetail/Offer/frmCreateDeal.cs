using DataAccess;
using DevExpress.XtraEditors;
using Entity;
using ErrorManagement;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace NSRetail
{
    public partial class frmCreateDeal : XtraForm
    {
        private const int OfferTypeBuyItemsFreeItems = 1006;
        private const int OfferTypeBuyNGetN = 1010;

        private DataRow SelectedDealType => (cmbOfferType.Properties.DataSource as DataTable)?.Rows
            .Cast<DataRow>().FirstOrDefault(row => Equals(row["OFFERTYPEID"], cmbOfferType.EditValue));

        private bool IsCombo => string.Equals(Convert.ToString(SelectedDealType?["OFFERTYPECODE"]),
            "COMBO", StringComparison.OrdinalIgnoreCase);

        public Offer offer { get; set; }
        public bool IsSave = false;
        
        public frmCreateDeal()
        {
            InitializeComponent();
        }

        private void frmAddDeal_Load(object sender, EventArgs e)
        {
            DisableControls();

            cmbOfferType.Properties.DataSource = new OfferRepository().GetOfferType(2);
            cmbOfferType.Properties.ValueMember = "OFFERTYPEID";
            cmbOfferType.Properties.DisplayMember = "OFFERTYPENAME";

            cmbFreeItemCode.Properties.DataSource = new ItemCodeRepository().GetItemPriceList();
            cmbFreeItemCode.Properties.ValueMember = "ITEMPRICEID";
            cmbFreeItemCode.Properties.DisplayMember = "ITEMNAME";

            if (Convert.ToInt32(offer.OfferID) > 0)
            {
                txtOfferCode.EditValue = offer.OfferCode;
                txtOfferName.EditValue = offer.OfferName;
                dtpStartDate.EditValue = offer.StartDate;
                dtpEndDate.EditValue = offer.EndDate;
                cmbOfferType.EditValue = offer.OfferTypeID;
                txtOfferValue.EditValue = offer.OfferValue;
                cmbFreeItemCode.EditValue = offer.FreeItemPriceID;
                txtNumberOfItems.EditValue = offer.NumberOfItems;
                txtFreeItemPrice.EditValue = offer.OfferThresholdPrice;
                txtNumberOfFreeItems.EditValue = offer.NumberOfFreeItems;

                txtOfferCode.Enabled = false;
                txtOfferName.Enabled = false;
                cmbOfferType.Enabled = false;
                txtOfferValue.Enabled = false;
                cmbFreeItemCode.Enabled = false;
                txtNumberOfFreeItems.Enabled = Equals(offer.OfferTypeID, OfferTypeBuyItemsFreeItems);
                txtNumberOfItems.Enabled = IsCombo || txtNumberOfFreeItems.Enabled;
                SetComboLayout();
                txtFreeItemPrice.Enabled = false;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (!dxValidationProvider1.Validate()) return;

                if(txtOfferValue.Enabled && txtOfferValue.EditValue == null)
                {
                    XtraMessageBox.Show("Deal value is required", "Mandatory", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtOfferValue.Focus();
                    return;

                }

                if (cmbFreeItemCode.Enabled && cmbFreeItemCode.EditValue == null)
                {
                    XtraMessageBox.Show("Free item is required", "Mandatory", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cmbFreeItemCode.Focus();
                    return;
                }

                if (txtNumberOfItems.Enabled && txtNumberOfItems.EditValue == null)
                {
                    XtraMessageBox.Show("Number of items is required", "Mandatory", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNumberOfItems.Focus();
                    return;
                }

                int minimumProducts = ToInt(txtNumberOfItems.EditValue);
                if (IsCombo && minimumProducts < 2)
                {
                    XtraMessageBox.Show("Enter at least two different products for a combo.",
                        "Combo Offer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNumberOfItems.Focus();
                    return;
                }

                if (txtNumberOfItems.Enabled && minimumProducts <= 0)
                {
                    XtraMessageBox.Show("Number of items must be greater than zero", "Invalid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNumberOfItems.Focus();
                    return;
                }

                if (txtNumberOfFreeItems.Enabled && txtNumberOfFreeItems.EditValue == null)
                {
                    XtraMessageBox.Show("Number of free items is required", "Mandatory", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNumberOfFreeItems.Focus();
                    return;
                }

                if (Equals(cmbOfferType.EditValue, OfferTypeBuyItemsFreeItems) &&
                    (!int.TryParse(txtNumberOfFreeItems.Text, System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.CurrentCulture, out int freeQuantity) || freeQuantity < 0))
                {
                    XtraMessageBox.Show("Enter a whole number of free items, or zero for buying items only.",
                        "Offer configuration", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNumberOfFreeItems.Focus();
                    return;
                }

                if (cmbOfferType.EditValue.Equals(1010) && txtNumberOfFreeItems.Enabled && ToInt(txtNumberOfFreeItems.EditValue) <= 0)
                {
                    XtraMessageBox.Show("Number of free items must be greater than zero", "Invalid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNumberOfFreeItems.Focus();
                    return;
                }

                if (txtFreeItemPrice.Enabled && txtFreeItemPrice.EditValue == null)
                {
                    XtraMessageBox.Show("Free item price is required", "Mandatory", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtFreeItemPrice.Focus();
                    return;
                }

                offer.OfferCode = txtOfferCode.EditValue;
                offer.OfferName = txtOfferName.EditValue;
                offer.StartDate = dtpStartDate.EditValue;
                offer.EndDate = dtpEndDate.EditValue;
                offer.OfferTypeID = cmbOfferType.EditValue;
                DataRow dataRow = SelectedDealType;
                offer.OfferTypeCode = dataRow["OFFERTYPECODE"];
                offer.OfferTypeName = cmbOfferType.Text;
                offer.AppliesToID = 1;
                offer.AppliesToName = "ITEM";
                offer.OfferValue = txtOfferValue.EditValue;
                offer.IsActive = true;
                if (cmbFreeItemCode.Enabled)
                {
                    offer.FreeItemPriceID = cmbFreeItemCode.EditValue;
                    DataRowView idataRow = cmbFreeItemCode.GetSelectedDataRow() as DataRowView;
                    offer.SKUcode = idataRow["SKUCODE"];
                    offer.ItemCode = idataRow["ITEMCODE"];
                    offer.ItemName = idataRow["ITEMNAME"];
                }
                offer.NumberOfItems = IsCombo ? minimumProducts : txtNumberOfItems.EditValue;
                offer.UserID = Utility.UserID;
                offer.OfferThresholdPrice = txtFreeItemPrice.EditValue;
                offer.NumberOfFreeItems = IsCombo ? 0 : txtNumberOfFreeItems.EditValue;
                offer.OfferID = new OfferRepository().SaveOffer(offer);
                this.IsSave = true;
                this.Close();
            }
            catch (OfferValidationException ex)
            {
                XtraMessageBox.Show(ex.Message, "Offer configuration", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                ErrorMgmt.ShowError(ex);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void SetComboLayout()
        {
            layoutControlGroup3.Visibility = IsCombo
                ? DevExpress.XtraLayout.Utils.LayoutVisibility.Never
                : DevExpress.XtraLayout.Utils.LayoutVisibility.Always;
            layoutControlGroup2.Text = IsCombo ? "Buying Requirement (different products)" : "Buying Requirement";
            txtNumberOfItems.Properties.MaskSettings.Set("mask", IsCombo ? "d" : "n");
        }

        private void cmbOfferType_EditValueChanged(object sender, EventArgs e)
        {
            if (Convert.ToInt32(offer.OfferID) > 0)
                return;
            SetComboLayout();
            layoutControlItem14.Text = "Offer Value";
            DisableControls();

            if (cmbOfferType.EditValue == null) return;
            if (IsCombo)
            {
                txtNumberOfItems.Enabled = true;
                return;
            }

            if (cmbOfferType.EditValue.Equals(1) ||
                cmbOfferType.EditValue.Equals(2) ||
                cmbOfferType.EditValue.Equals(3))
            {
                txtOfferValue.Enabled = true;
            }
            else
            {
                txtFreeItemPrice.Enabled = true;
                cmbFreeItemCode.Enabled = true;

                if (cmbOfferType.EditValue.Equals(1004))
                {
                    layoutControlItem14.Text = "Bill Value";
                    txtOfferValue.Enabled = true;
                }
                else if (cmbOfferType.EditValue.Equals(1005))
                {
                    layoutControlItem14.Text = "Bill Value of sub items";
                    txtOfferValue.Enabled = true;
                }
                else if (cmbOfferType.EditValue.Equals(OfferTypeBuyItemsFreeItems)
                    || cmbOfferType.EditValue.Equals(OfferTypeBuyNGetN))
                {
                    txtNumberOfItems.Enabled = true;
                    txtNumberOfFreeItems.Enabled = true;
                    txtFreeItemPrice.Enabled = false;
                    cmbFreeItemCode.Enabled = false;
                }
            }
        }

        private void DisableControls()
        {
            cmbFreeItemCode.Enabled = false;
            cmbFreeItemCode.EditValue = null;
            txtNumberOfItems.Enabled = false;
            txtNumberOfItems.EditValue = null;
            txtOfferValue.Enabled = false;
            txtOfferValue.EditValue = null;
            txtFreeItemPrice.Enabled = false;
            txtFreeItemPrice.EditValue = null;
            txtNumberOfFreeItems.EditValue = null;
            txtNumberOfFreeItems.Enabled = false;
        }

        private int ToInt(object value)
        {
            return int.TryParse(Convert.ToString(value), out int result) ? result : 0;
        }
    }
}
