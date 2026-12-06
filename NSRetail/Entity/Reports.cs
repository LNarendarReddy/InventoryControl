using System.Data;

namespace Entity
{
    public class Reports
    {
        
    }

    public class DealerIndent : EntityBase
    {
        public object SupplierIndentID { get; set; }
        public object supplierID { get; set; }
        public object CategoryID { get; set; }
        public object IndentDays { get; set; }
        public object SafetyDays { get; set; }
        public object Status { get; set; }
        public object StatusText { get; set; }
        public int IsApproved { get; set; }
        public object IndentNo { get; set; }
        public object MobileNo { get; set; }
        public object BranchID { get; set; }
        public object BranchName { get; set; }
        public object BranchAddress { get; set; }
        public DataSet dsSupplierIndent { get; set; }

        public object IndentType { get; set; }
    }


    public enum IndentStatus
    {
        Draft = 14,
        Approved = 15,
        Rejected = 17,
        Closed = 16
    }

    public class CreditBillPayment : EntityBase
    {
        public object CreditBillPaymentID { get; set; }

        public object BillNumber { get; set; }

        public object CustomerName { get; set; }

        public object CustomerNumber { get; set; }

        public object CustomerGST { get; set; }

        public object MOPValue { get; set; }

        public object Status { get; set; }
        
    }

    public class BranchExpense : EntityBase
    {
        public object BranchExpenseID { get; set; }

        public object BranchExpenseTypeID { get; set; }

        public object Amount { get; set; }

        public object BillImage { get; set; }

        /// <summary>Dropbox path relative to /NSRetail/Backups/Expense_Images, e.g. 2026/12/12_{guid}</summary>
        public object ExpenseImagePath { get; set; }

        public object BranchID { get; set; }
        public object Branch { get; set; }
    }
}
