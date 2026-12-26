namespace NSRetail.ReportForms.Stock.TransactionReports
{
    partial class ucClosureMode
    {
        private void InitializeComponent()
        {
            this.mode = new DevExpress.XtraEditors.RadioGroup();
            ((System.ComponentModel.ISupportInitialize)(this.mode.Properties)).BeginInit();
            this.SuspendLayout();
            //
            // mode
            //
            this.mode.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mode.Name = "mode";
            this.mode.Properties.Columns = 2;
            this.mode.Properties.Items.AddRange(new DevExpress.XtraEditors.Controls.RadioGroupItem[] {
                new DevExpress.XtraEditors.Controls.RadioGroupItem(false, "Processed"),
                new DevExpress.XtraEditors.Controls.RadioGroupItem(true, "Running")});
            this.mode.EditValue = false;
            this.mode.Size = new System.Drawing.Size(348, 33);
            this.mode.TabIndex = 0;
            this.mode.EditValueChanged += new System.EventHandler(this.ModeChanged);
            //
            // ucClosureMode
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Inherit;
            this.Controls.Add(this.mode);
            this.Name = "ucClosureMode";
            this.Size = new System.Drawing.Size(348, 24);
            ((System.ComponentModel.ISupportInitialize)(this.mode.Properties)).EndInit();
            this.ResumeLayout(false);
        }

        private DevExpress.XtraEditors.RadioGroup mode;
    }
}
