namespace NSRetail.ReportForms.Branch.POSReports
{
    partial class frmGatewayTransactions
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.pnlTop = new DevExpress.XtraEditors.PanelControl();
            this.lblPaymentMode = new DevExpress.XtraEditors.LabelControl();
            this.cmbPaymentMode = new DevExpress.XtraEditors.LookUpEdit();
            this.lblTransaction = new DevExpress.XtraEditors.LabelControl();
            this.cmbTransaction = new DevExpress.XtraEditors.LookUpEdit();
            this.tabJson = new DevExpress.XtraTab.XtraTabControl();
            this.tpRequest = new DevExpress.XtraTab.XtraTabPage();
            this.jvRequest = new NSRetail.Utilities.ucJsonViewer();
            this.tpResponse = new DevExpress.XtraTab.XtraTabPage();
            this.jvResponse = new NSRetail.Utilities.ucJsonViewer();
            this.tpConfig = new DevExpress.XtraTab.XtraTabPage();
            this.jvConfig = new NSRetail.Utilities.ucJsonViewer();
            ((System.ComponentModel.ISupportInitialize)(this.pnlTop)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.cmbPaymentMode.Properties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.cmbTransaction.Properties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabJson)).BeginInit();
            this.pnlTop.SuspendLayout();
            this.tabJson.SuspendLayout();
            this.tpRequest.SuspendLayout();
            this.tpResponse.SuspendLayout();
            this.tpConfig.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlTop
            // 
            this.pnlTop.Controls.Add(this.lblPaymentMode);
            this.pnlTop.Controls.Add(this.cmbPaymentMode);
            this.pnlTop.Controls.Add(this.lblTransaction);
            this.pnlTop.Controls.Add(this.cmbTransaction);
            this.pnlTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTop.Location = new System.Drawing.Point(0, 0);
            this.pnlTop.Name = "pnlTop";
            this.pnlTop.Size = new System.Drawing.Size(1175, 48);
            this.pnlTop.TabIndex = 0;
            // 
            // lblPaymentMode
            // 
            this.lblPaymentMode.Location = new System.Drawing.Point(12, 15);
            this.lblPaymentMode.Name = "lblPaymentMode";
            this.lblPaymentMode.Size = new System.Drawing.Size(100, 17);
            this.lblPaymentMode.TabIndex = 0;
            this.lblPaymentMode.Text = "Payment Mode";
            // 
            // cmbPaymentMode
            // 
            this.cmbPaymentMode.Location = new System.Drawing.Point(125, 12);
            this.cmbPaymentMode.Name = "cmbPaymentMode";
            this.cmbPaymentMode.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] {
            new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)});
            this.cmbPaymentMode.Properties.Columns.AddRange(new DevExpress.XtraEditors.Controls.LookUpColumnInfo[] {
            new DevExpress.XtraEditors.Controls.LookUpColumnInfo("MOPNAME", "Payment Mode"),
            new DevExpress.XtraEditors.Controls.LookUpColumnInfo("MOPVALUE", "Amount")});
            this.cmbPaymentMode.Properties.DisplayMember = "MOPNAME";
            this.cmbPaymentMode.Properties.NullText = "Select a payment mode";
            this.cmbPaymentMode.Properties.ValueMember = "MOPID";
            this.cmbPaymentMode.Size = new System.Drawing.Size(250, 24);
            this.cmbPaymentMode.TabIndex = 1;
            this.cmbPaymentMode.EditValueChanged += new System.EventHandler(this.cmbPaymentMode_EditValueChanged);
            // 
            // lblTransaction
            // 
            this.lblTransaction.Location = new System.Drawing.Point(405, 15);
            this.lblTransaction.Name = "lblTransaction";
            this.lblTransaction.Size = new System.Drawing.Size(100, 17);
            this.lblTransaction.TabIndex = 2;
            this.lblTransaction.Text = "Transaction";
            // 
            // cmbTransaction
            // 
            this.cmbTransaction.Location = new System.Drawing.Point(500, 12);
            this.cmbTransaction.Name = "cmbTransaction";
            this.cmbTransaction.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] {
            new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)});
            this.cmbTransaction.Properties.Columns.AddRange(new DevExpress.XtraEditors.Controls.LookUpColumnInfo[] {
            new DevExpress.XtraEditors.Controls.LookUpColumnInfo("TRANSACTIONDATAID", "Transaction ID"),
            new DevExpress.XtraEditors.Controls.LookUpColumnInfo("AMOUNT", "Amount"),
            new DevExpress.XtraEditors.Controls.LookUpColumnInfo("CREATEDDATE", "Date", 20, DevExpress.Utils.FormatType.DateTime, "G", true, DevExpress.Utils.HorzAlignment.Default)});
            this.cmbTransaction.Properties.DisplayMember = "DISPLAYTEXT";
            this.cmbTransaction.Properties.NullText = "";
            this.cmbTransaction.Properties.ValueMember = "TRANSACTIONDATAID";
            this.cmbTransaction.Size = new System.Drawing.Size(520, 24);
            this.cmbTransaction.TabIndex = 3;
            this.cmbTransaction.EditValueChanged += new System.EventHandler(this.cmbTransaction_EditValueChanged);
            // 
            // tabJson
            // 
            this.tabJson.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabJson.Location = new System.Drawing.Point(0, 48);
            this.tabJson.Name = "tabJson";
            this.tabJson.SelectedTabPage = this.tpResponse;
            this.tabJson.Size = new System.Drawing.Size(1175, 683);
            this.tabJson.TabIndex = 1;
            this.tabJson.TabPages.AddRange(new DevExpress.XtraTab.XtraTabPage[] {
            this.tpResponse,
            this.tpRequest,
            this.tpConfig});
            // 
            // tpRequest
            // 
            this.tpRequest.Controls.Add(this.jvRequest);
            this.tpRequest.Name = "tpRequest";
            this.tpRequest.Size = new System.Drawing.Size(1173, 653);
            this.tpRequest.Text = "Request";
            // 
            // jvRequest
            // 
            this.jvRequest.Dock = System.Windows.Forms.DockStyle.Fill;
            this.jvRequest.Location = new System.Drawing.Point(0, 0);
            this.jvRequest.Name = "jvRequest";
            this.jvRequest.Size = new System.Drawing.Size(1173, 653);
            this.jvRequest.TabIndex = 0;
            // 
            // tpResponse
            // 
            this.tpResponse.Controls.Add(this.jvResponse);
            this.tpResponse.Name = "tpResponse";
            this.tpResponse.Size = new System.Drawing.Size(1173, 653);
            this.tpResponse.Text = "Response";
            // 
            // jvResponse
            // 
            this.jvResponse.Dock = System.Windows.Forms.DockStyle.Fill;
            this.jvResponse.Location = new System.Drawing.Point(0, 0);
            this.jvResponse.Name = "jvResponse";
            this.jvResponse.Size = new System.Drawing.Size(1173, 653);
            this.jvResponse.TabIndex = 0;
            // 
            // tpConfig
            // 
            this.tpConfig.Controls.Add(this.jvConfig);
            this.tpConfig.Name = "tpConfig";
            this.tpConfig.Size = new System.Drawing.Size(1173, 653);
            this.tpConfig.Text = "Additional Config";
            // 
            // jvConfig
            // 
            this.jvConfig.Dock = System.Windows.Forms.DockStyle.Fill;
            this.jvConfig.Location = new System.Drawing.Point(0, 0);
            this.jvConfig.Name = "jvConfig";
            this.jvConfig.Size = new System.Drawing.Size(1173, 653);
            this.jvConfig.TabIndex = 0;
            // 
            // frmGatewayTransactions
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1175, 731);
            this.Controls.Add(this.tabJson);
            this.Controls.Add(this.pnlTop);
            this.IconOptions.ShowIcon = false;
            this.KeyPreview = true;
            this.Name = "frmGatewayTransactions";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Payment Gateway Transactions";
            this.Load += new System.EventHandler(this.frmGatewayTransactions_Load);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.frmGatewayTransactions_KeyDown);
            ((System.ComponentModel.ISupportInitialize)(this.pnlTop)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.cmbPaymentMode.Properties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.cmbTransaction.Properties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabJson)).EndInit();
            this.pnlTop.ResumeLayout(false);
            this.pnlTop.PerformLayout();
            this.tabJson.ResumeLayout(false);
            this.tpRequest.ResumeLayout(false);
            this.tpResponse.ResumeLayout(false);
            this.tpConfig.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private DevExpress.XtraEditors.PanelControl pnlTop;
        private DevExpress.XtraEditors.LabelControl lblPaymentMode;
        private DevExpress.XtraEditors.LookUpEdit cmbPaymentMode;
        private DevExpress.XtraEditors.LabelControl lblTransaction;
        private DevExpress.XtraEditors.LookUpEdit cmbTransaction;
        private DevExpress.XtraTab.XtraTabControl tabJson;
        private DevExpress.XtraTab.XtraTabPage tpRequest;
        private NSRetail.Utilities.ucJsonViewer jvRequest;
        private DevExpress.XtraTab.XtraTabPage tpResponse;
        private NSRetail.Utilities.ucJsonViewer jvResponse;
        private DevExpress.XtraTab.XtraTabPage tpConfig;
        private NSRetail.Utilities.ucJsonViewer jvConfig;
    }
}
