using DevExpress.XtraEditors;
using DevExpress.XtraTreeList.Nodes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NSRetail.Utilities
{
    /// <summary>
    /// Read-only JSON viewer: a searchable tree and the indented text.
    /// Content that is not valid JSON is shown unchanged on the text tab.
    /// </summary>
    public partial class ucJsonViewer : XtraUserControl
    {
        public ucJsonViewer()
        {
            InitializeComponent();
        }

        public void ShowJson(string json)
        {
            JToken token = ParseJson(json, out string text);
            txtJson.Text = text;

            tlJson.BeginUnboundLoad();
            try
            {
                tlJson.ClearNodes();
                if (token != null)
                    AddNode(null, "root", token);
            }
            finally
            {
                tlJson.EndUnboundLoad();
            }

            tpTree.PageEnabled = token != null;
            tabMain.SelectedTabPage = token != null ? tpTree : tpText;
            if (token != null)
                tlJson.ExpandAll();
        }

        /// <summary>
        /// Returns null when there is no valid JSON; text is what the text tab should show.
        /// </summary>
        internal static JToken ParseJson(string json, out string text)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                text = "(no data)";
                return null;
            }

            try
            {
                // Keep dates and amounts exactly as the gateway sent them
                JToken token = JsonConvert.DeserializeObject<JToken>(json, new JsonSerializerSettings
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Decimal
                });
                text = token == null ? json : token.ToString(Formatting.Indented);
                return token;
            }
            catch (JsonException)
            {
                text = json;
                return null;
            }
        }

        private void AddNode(TreeListNode parent, string key, JToken token)
        {
            TreeListNode node = tlJson.AppendNode(new object[] { key, GetDisplayValue(token) }, parent);

            if (token is JObject obj)
            {
                foreach (JProperty property in obj.Properties())
                    AddNode(node, property.Name, property.Value);
            }
            else if (token is JArray array)
            {
                for (int i = 0; i < array.Count; i++)
                    AddNode(node, $"[{i}]", array[i]);
            }
        }

        private static string GetDisplayValue(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    return "{ }";
                case JTokenType.Array:
                    return $"[{((JArray)token).Count} items]";
                case JTokenType.String:
                    return (string)token;
                default:
                    return token.ToString(Formatting.None);
            }
        }
    }
}
