using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging.Messages;
using DevExpress.Drawing.Internal.Fonts.Interop;
using NSRetailLiteApp.Models;
using NSRetailLiteApp.Views.StockEntry;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NSRetailLiteApp.ViewModels.StockEntry
{
    public partial class StockEntryDetailListViewModel : BaseViewModel
    {
        [ObservableProperty]
        private StockEntryModel _stockEntryModel;

        [ObservableProperty]
        private bool _enableClean;

        [ObservableProperty]
        private ObservableCollection<StockEntryDetailModel> _filteredStockEntryDetails;

        public IAsyncRelayCommand AddStockEntryDetailCommand { get; }

        public IAsyncRelayCommand SubmitStockEntryCommand { get; }

        public IAsyncRelayCommand DiscardStockEntryCommand { get; }

        public IAsyncRelayCommand EditInvoiceNoCommand { get; }

        public IAsyncRelayCommand CleanInvoiceCommand { get; }


        public IAsyncRelayCommand<StockEntryDetailModel> EditStockEntryDetailCommand { get; }

        public IAsyncRelayCommand<StockEntryDetailModel> DeleteStockEntryDetailCommand { get; }

        public StockEntryDetailListViewModel(StockEntryModel stockEntryModel)
        {
            StockEntryModel = stockEntryModel;
            StockEntryModel.UserID = HomePageViewModel.User.UserId;
            FilteredStockEntryDetails = stockEntryModel.StockEntryDetailList;

            AddStockEntryDetailCommand = new AsyncRelayCommand(AddStockEntryDetail);
            SubmitStockEntryCommand = new AsyncRelayCommand(SubmitStockEntry);
            DiscardStockEntryCommand = new AsyncRelayCommand(DiscardStockEntry);
            CleanInvoiceCommand = new AsyncRelayCommand(CleanInvoice);
            EditStockEntryDetailCommand = new AsyncRelayCommand<StockEntryDetailModel>(EditStockEntryDetail);
            DeleteStockEntryDetailCommand = new AsyncRelayCommand<StockEntryDetailModel>(DeleteStockEntryDetail);

            EditInvoiceNoCommand = new AsyncRelayCommand(EditInvoiceNo);
            EnableClean = stockEntryModel.SupplierId > 0;
        }

        private async Task EditInvoiceNo()
        {
            StockEntryModel stockEntryModel = new()
            {
                SupplierId = StockEntryModel.SupplierId,
                SupplierName = StockEntryModel.SupplierName,
                CategoryId = StockEntryModel.CategoryId,
                CategoryName = StockEntryModel.CategoryName,
                SupplierIndentId = StockEntryModel.SupplierIndentId,
                SupplierIndentNo = StockEntryModel.SupplierIndentNo,
                SupplierGSTIN = StockEntryModel.SupplierGSTIN,
                InvoiceDate = StockEntryModel.InvoiceDate,
                StockEntryId = StockEntryModel.StockEntryId,
                SupplierInvoiceNo = StockEntryModel.SupplierInvoiceNo
            };
            var stockEntryViewModel = new StockEntryViewModel(stockEntryModel);
            stockEntryViewModel.SaveComplete += StockEntryViewModel_SaveComplete;
            await ShowPopup(stockEntryModel, new InvoiceDetailsPage(stockEntryViewModel));
        }

        private void StockEntryViewModel_SaveComplete(object? sender, EventArgs e)
        {
            Reload();
        }

        [RelayCommand]
        public async Task PerformSearch(string search = null)
        {
            if (string.IsNullOrEmpty(search))
            {
                FilteredStockEntryDetails = StockEntryModel.StockEntryDetailList;
                return;
            }

            search = search.ToLower();
            FilteredStockEntryDetails
                = new ObservableCollection<StockEntryDetailModel>(
                    StockEntryModel.StockEntryDetailList
                    .Where(x => x.ItemName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                    || (x.ItemCode ?? string.Empty).Contains(search, StringComparison.CurrentCultureIgnoreCase)
                    || x.SKUCode.Contains(search, StringComparison.CurrentCultureIgnoreCase)));

            if (FilteredStockEntryDetails.Count == 0) // no items found, try database
            {
                Item item = new();

                item = await GetAsync("StockEntry_v2/getitembycode", item
                    , new Dictionary<string, string?>()
                    {
                    { "ItemCode", search }
                    }, displayAlert: true);

                if (item.Exception != null) return;

                FilteredStockEntryDetails
                = new ObservableCollection<StockEntryDetailModel>(
                    StockEntryModel.StockEntryDetailList.Where(x => x.ItemID == item.ItemID));
            }
        }

        private async Task DeleteStockEntryDetail(StockEntryDetailModel? model)
        {
            if (model == null) return;

            string confirmMessage = "Are you sure you want to delete invoice entry the following item?";
            confirmMessage += $"\n\n\t {model.ItemName}";
            confirmMessage += $"\n\n\t\t EAN : {model.ItemCode}";
            confirmMessage += $"\n\t\t MRP : {model.MRP}";
            confirmMessage += $"\n\t\t Qty\\Wght : {(model.IsOpenItem ? model.WeightInKGs : model.Quantity)}";

            if (!await DisplayAlert("Confirm", confirmMessage, "Yes", "No")) return;

            model = await PostAsync("StockEntry_v2/deleteinvoicedetail", model
                    , new Dictionary<string, string?>()
                    {
                        { "StockEntryDetailID", model.StockEntryDetailId.ToString() },
                        { "UserID", HomePageViewModel.User.UserId.ToString() }
                    }, displayAlert: true, showResponse: true);

            if (model.Exception == null)
            {
                await Reload(); //to refresh serial #s
            }
        }

        private async Task EditStockEntryDetail(StockEntryDetailModel? model)
        {
            if (model == null) return;

            await RedirectToPage(StockEntryModel, new StockEntryDetailPage(new StockEntryDetailViewModel(model, StockEntryModel)), false);
        }

        private async Task DiscardStockEntry()
        {
            if (!await DisplayAlert("Confirm", "Are you sure you want to discard stock entry invoice?", "Yes", "No")) return;

            StockEntryModel stockEntry = StockEntryModel;
            stockEntry = await PostAsync("StockEntry_v2/discardinvoice", stockEntry
                , new Dictionary<string, string?>()
                {
                    { "StockEntryID", stockEntry.StockEntryId.ToString() },
                    { "UserID", HomePageViewModel.User.UserId.ToString() }
                }, displayAlert: true, showResponse: true);

            if (stockEntry.Exception == null)
            {
                Pop();
            }
        }

        private async Task CleanInvoice()
        {
            if (!await DisplayAlert("Confirm", "Are you sure you want to clean stock entry invoice, all unmapped items will be deleted?", "Yes", "No")) return;

            StockEntryModel stockEntry = StockEntryModel;
            var itemsToDelete = stockEntry.StockEntryDetailList.Where(x => x.ItemCodeID == 0).ToList();

            if (itemsToDelete.Count == 0)
            {
                await DisplayAlert("Clean", "No items found to delete", "OK");
                return;
            }

            string confirmMessage = $"Are you sure you want to clean the invoice? {itemsToDelete.Count} will be deleted";
            confirmMessage += $"\n\n\t Total items: {stockEntry.StockEntryDetailList.Count}";
            confirmMessage += $"\n\n\t\t Mapped items : {stockEntry.StockEntryDetailList.Count - itemsToDelete.Count}";
            confirmMessage += $"\n\t\t Un-mapped items : {itemsToDelete.Count}";

            if (!await DisplayAlert("Confirm", confirmMessage, "Yes", "No")) return;

            foreach (var item in itemsToDelete)
            {
                var deleted = await PostAsync("StockEntry_v2/deleteinvoicedetail", item
                      , new Dictionary<string, string?>()
                      {
                        { "StockEntryDetailID", item.StockEntryDetailId.ToString() },
                        { "UserID", HomePageViewModel.User.UserId.ToString() }
                      }, displayAlert: true, showResponse: false, skipParse: true);

                if (deleted.Exception != null) return;
            }

            DisplayAlert("Success", "Invoice cleanup completed", "OK");
            await Reload(); //to refresh serial #s
        }

        private async Task SubmitStockEntry()
        {
            if (!StockEntryModel.StockEntryDetailList.Any())
            {
                DisplayErrorMessage("No items to submit");
                return;
            }

            if (StockEntryModel.StockEntryDetailList.Any(x => x.ItemCodePending))
            {
                DisplayErrorMessage("One or more items do not have item code and MRP entered");
                return;
            }

            if (!await DisplayAlert("Confirm", "Are you sure you want to submit stock invoice entry?", "Yes", "No")) return;

            StockEntryModel stockEntry = StockEntryModel;
            stockEntry.UserID = HomePageViewModel.User.UserId;
            stockEntry = await PostAsync("StockEntry_v2/updateinvoice", stockEntry
                , new Dictionary<string, string?>() { { "StockEntryID", stockEntry.StockEntryId.ToString() } }
                , displayAlert: true, showResponse: true);

            if (stockEntry.Exception == null)
            {
                Pop();
            }
        }

        private async Task AddStockEntryDetail()
        {
            try
            {
                StockEntryDetailModel stockEntryDetailModel = new() { StockEntryId = StockEntryModel.StockEntryId };
                await RedirectToPage(StockEntryModel, new StockEntryDetailPage(new StockEntryDetailViewModel(stockEntryDetailModel, null)), false);
            }
            catch (Exception ex) { DisplayErrorMessage(ex.StackTrace); }
        }

        public async Task Reload()
        {
            var stockEntryModel = StockEntryModel;
            stockEntryModel = await GetAsync("stockentry_v2/getinvoice", stockEntryModel, new Dictionary<string, string?>() 
                { 
                    { "UserID", HomePageViewModel.User.UserId.ToString() },
                    { "StockEntryID", stockEntryModel.StockEntryId.ToString() },
                }, true);
            stockEntryModel.UserID = HomePageViewModel.User.UserId;
            StockEntryModel = stockEntryModel;
            PerformSearch();
        }
    }
}
