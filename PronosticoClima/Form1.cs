using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using System.Xml.Linq;

namespace PronosticoClima
{
    public partial class Form1 : Form
    {
        private readonly MotorIA _motorIA = new();

        private DataGridView dgvPercent = null!;
        private Label lblTitle = null!;
        private PictureBox pbLogo = null!;
        private TextBox txtEstacion = null!;
        private TextBox txtAnio = null!;
        private Button btnBuscar = null!;
        private Button btnSincronizar = null!;
        private SplitContainer splitContainer = null!;
        
        private TabControl tabControlAnalisis = null!;
        private Chart chartClima = null!;
        private Label lblDescripcionGrafico = null!;
        
        private RichTextBox rtbChat = null!;
        private TextBox txtChatInput = null!;
        private Button btnChatSend = null!;

        public Form1()
        {
            InitializeComponent();
            WindowConfiguration();
            CreateVisualControls();
            
            // Auto-arranque seguro: carga datos y entrena automáticamente si hay histórico
            this.Shown += async (s, e) => await InicializarSistemaSeguroAsync();
        }

        private async Task InicializarSistemaSeguroAsync()
        {
            try
            {
                CargarDatosFiltrados();
                
                if (!_motorIA.EstaEntrenado && dgvPercent.Rows.Count > 0)
                {
                    AgregarMensajeChat("⚙️ SISTEMA:", "Detectando datos históricos... Compilando red neuronal en segundo plano.", Color.DarkOrange);
                    await _motorIA.EntrenarModeloAsync((log) => { }); // Ejecución silenciosa
                    AgregarMensajeChat("⚙️ SISTEMA:", "Modelos no lineales listos. Ya puedes consultarme.", Color.Green);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo conectar a la base de datos SQL.\n\nDetalle:\n{ex.Message}", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void WindowConfiguration()
        {
            this.Text = "Desglose Climático IA - RLHF Automatizado";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.AntiqueWhite;
            this.Size = new Size(1300, 800);
            this.MinimumSize = new Size(1000, 650);
            if (File.Exists("logo.ico")) this.Icon = new Icon("logo.ico");
        }

        private void CreateVisualControls()
        {
            Panel panelTop = new() { Dock = DockStyle.Top, Height = 60, BackColor = Color.AntiqueWhite };
            pbLogo = new PictureBox { Location = new Point(20, 14), Size = new Size(32, 32), SizeMode = PictureBoxSizeMode.Zoom };
            if (File.Exists("logo.png")) pbLogo.Image = Image.FromFile("logo.png");

            lblTitle = new Label { Text = "📊 Panel de Control IA Autónomo", Location = new Point(62, 18), AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.MidnightBlue };

            FlowLayoutPanel panelSearch = new() { Dock = DockStyle.Right, Width = 620, Height = 60, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(5, 14, 10, 0), WrapContents = false, BackColor = Color.Transparent };

            btnSincronizar = new Button { Text = "📁 Cargar XML", Size = new Size(100, 28), BackColor = Color.DarkSeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 15, 0) };
            btnSincronizar.Click += BtnClick_Synchronize;

            Label lblEst = new() { Text = "Est.:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.MidnightBlue, Margin = new Padding(2, 5, 2, 0) };
            txtEstacion = new TextBox { Text = "", Size = new Size(60, 25), Font = new Font("Segoe UI", 9), PlaceholderText = "AL001", Margin = new Padding(2, 2, 10, 0) };
            Label lblAnio = new() { Text = "Año:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.MidnightBlue, Margin = new Padding(2, 5, 2, 0) };
            txtAnio = new TextBox { Text = "2026", Size = new Size(50, 25), Font = new Font("Segoe UI", 9), Margin = new Padding(2, 2, 10, 0) };

            btnBuscar = new Button { Text = "Buscar", Size = new Size(70, 28), BackColor = Color.LightSteelBlue, FlatStyle = FlatStyle.Flat };
            btnBuscar.Click += BtnBuscar_Click;

            panelSearch.Controls.Add(btnSincronizar); panelSearch.Controls.Add(lblEst); panelSearch.Controls.Add(txtEstacion); panelSearch.Controls.Add(lblAnio); panelSearch.Controls.Add(txtAnio); panelSearch.Controls.Add(btnBuscar);
            panelTop.Controls.Add(pbLogo); panelTop.Controls.Add(lblTitle); panelTop.Controls.Add(panelSearch);

            splitContainer = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 700, BackColor = Color.LightGray };
            dgvPercent = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None };
            splitContainer.Panel1.Controls.Add(dgvPercent);

            tabControlAnalisis = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9, FontStyle.Regular) };

            TabPage tabGrafico = new("📈 Evolución Histórica"); 
            TabPage tabChatbot = new("💬 Asistente IA (RLHF Continuo)");

            // Gráfico
            lblDescripcionGrafico = new Label { Dock = DockStyle.Bottom, Height = 60, BackColor = Color.WhiteSmoke, ForeColor = Color.DimGray, Padding = new Padding(10), Font = new Font("Segoe UI", 9, FontStyle.Italic), Text = "ℹ️ Interpretación: Visualización de datos base." };
            chartClima = new Chart { Dock = DockStyle.Fill };
            ChartArea chartArea = new("Principal"); chartArea.AxisX.LabelStyle.Format = "yyyy-MM-dd"; chartClima.ChartAreas.Add(chartArea);
            Series serieTemp = new("Temperatura Media (°C)") { ChartType = SeriesChartType.Line, Color = Color.SteelBlue, BorderWidth = 2 };
            chartClima.Series.Add(serieTemp);
            tabGrafico.Controls.Add(chartClima); tabGrafico.Controls.Add(lblDescripcionGrafico);

            // Chatbot
            Panel panelChatBase = new() { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(5) };
            txtChatInput = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), Multiline = true };
            txtChatInput.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ProcesarMensajeChatbot(); } };
            btnChatSend = new Button { Text = "Enviar", Dock = DockStyle.Right, Width = 70, BackColor = Color.MidnightBlue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnChatSend.Click += (s, e) => ProcesarMensajeChatbot();
            panelChatBase.Controls.Add(txtChatInput); panelChatBase.Controls.Add(btnChatSend);
            
            rtbChat = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.WhiteSmoke, Font = new Font("Segoe UI", 10), Padding = new Padding(10) };
            AgregarMensajeChat("🤖 IA:", "Hola. Corrígeme con 'Fallo: [número]' o confírmame con 'Recompensa'. Aprenderé automáticamente de ti.", Color.MidnightBlue);
            tabChatbot.Controls.Add(rtbChat); tabChatbot.Controls.Add(panelChatBase);

            tabControlAnalisis.TabPages.Add(tabGrafico); tabControlAnalisis.TabPages.Add(tabChatbot);
            splitContainer.Panel2.Controls.Add(tabControlAnalisis);
            this.Controls.Add(splitContainer); this.Controls.Add(panelTop);
        }

        private async void ProcesarMensajeChatbot()
        {
            string consulta = txtChatInput.Text.Trim();
            if (string.IsNullOrEmpty(consulta)) return;

            AgregarMensajeChat("👤 Tú:", consulta, Color.DimGray);
            txtChatInput.Clear();

            string respuesta = _motorIA.ProcesarConsultaChatbot(consulta);
            AgregarMensajeChat("🤖 IA:", respuesta, Color.MidnightBlue);

            // AUTOMATIZACIÓN RLHF: Si es un feedback, disparamos el entrenamiento
            string textoLow = consulta.ToLower();
            if (textoLow.StartsWith("fallo") || textoLow.StartsWith("error") || 
                textoLow.StartsWith("recompensa") || textoLow.StartsWith("acierto") || textoLow.StartsWith("premio"))
            {
                btnChatSend.Enabled = false;
                AgregarMensajeChat("⚙️ SISTEMA:", "Auto-ajuste de parámetros en progreso. Recompilando nodos...", Color.DarkOrange);
                
                await _motorIA.EntrenarModeloAsync((_) => { }); 
                
                AgregarMensajeChat("⚙️ SISTEMA:", "Evolución completada. Red neuronal adaptada al nuevo feedback.", Color.Green);
                btnChatSend.Enabled = true;
            }
        }

        private void AgregarMensajeChat(string autor, string mensaje, Color colorAutor)
        {
            rtbChat.SelectionStart = rtbChat.TextLength;
            rtbChat.SelectionLength = 0;
            rtbChat.SelectionColor = colorAutor;
            rtbChat.SelectionFont = new Font(rtbChat.Font, FontStyle.Bold);
            rtbChat.AppendText($"{autor} ");
            
            rtbChat.SelectionColor = Color.Black;
            rtbChat.SelectionFont = new Font(rtbChat.Font, FontStyle.Regular);
            rtbChat.AppendText($"{mensaje}\n\n");
            rtbChat.ScrollToCaret();
        }

        private async void BtnClick_Synchronize(object? s, EventArgs eventArgs)
        {
            using OpenFileDialog openFileDialog = new();
            openFileDialog.Filter = "Archivos XML (*.xml)|*.xml";
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string rutaXml = openFileDialog.FileName;
                string connectionString = "Server=localhost,1433;Database=master;User Id=sa;Password=ClimaDocker2026!;TrustServerCertificate=True;";
                string getText(XElement padre, params string[] etiquetas)
                {
                    foreach (var etiqueta in etiquetas) { var el = padre.Element(etiqueta); if (el != null) return el.Value; }
                    return "0";
                }

                HashSet<string> registrosUnicos = new();
                DataTable dt = new();
                dt.Columns.Add("Estacion", typeof(string)); dt.Columns.Add("Fecha", typeof(DateTime));
                dt.Columns.Add("HumedadMax", typeof(float)); dt.Columns.Add("HumedadMed", typeof(float));
                dt.Columns.Add("HumedadMin", typeof(float)); dt.Columns.Add("TempMedia", typeof(float)); dt.Columns.Add("LluviaMm", typeof(float));

                XDocument doc = XDocument.Load(rutaXml);
                var elementosDiario = doc.Descendants().Where(x => x.Name.LocalName.Equals("Diario", StringComparison.OrdinalIgnoreCase) || x.Name.LocalName.Equals("Diario_OpenData", StringComparison.OrdinalIgnoreCase));

                foreach (var d in elementosDiario)
                {
                    string estacion = getText(d, "COD_EST", "cod_est", "Cod_Est");
                    string fechaStr = getText(d, "FECHA", "fecha", "Fecha");
                    if (fechaStr.Contains("T")) fechaStr = fechaStr.Split('T')[0];
                    string claveUnica = $"{estacion}_{fechaStr}";
                    if (registrosUnicos.Contains(claveUnica)) continue;
                    registrosUnicos.Add(claveUnica);

                    DataRow row = dt.NewRow();
                    row["Estacion"] = estacion; row["Fecha"] = DateTime.TryParse(fechaStr, out DateTime f) ? f : DBNull.Value;
                    float.TryParse(getText(d, "H_R_MED"), System.Globalization.NumberStyles.Any, System.Globalization.NumberFormatInfo.InvariantInfo, out float hMed);
                    float.TryParse(getText(d, "T_MED"), System.Globalization.NumberStyles.Any, System.Globalization.NumberFormatInfo.InvariantInfo, out float tMed);
                    float.TryParse(getText(d, "LLUVIA", "Lluvia"), System.Globalization.NumberStyles.Any, System.Globalization.NumberFormatInfo.InvariantInfo, out float lluvia);
                    row["HumedadMax"] = hMed; row["HumedadMed"] = hMed; row["HumedadMin"] = hMed; row["TempMedia"] = tMed; row["LluviaMm"] = lluvia;
                    dt.Rows.Add(row);
                }
                
                if (dt.Rows.Count > 0)
                {
                    using (SqlConnection conexion = new(connectionString))
                    {
                        conexion.Open();
                        using (SqlBulkCopy bulkCopy = new(conexion))
                        {
                            bulkCopy.DestinationTableName = "ClimaHistorico";
                            foreach (DataColumn col in dt.Columns) bulkCopy.ColumnMappings.Add(col.ColumnName, col.ColumnName);
                            bulkCopy.WriteToServer(dt);
                        }
                    }
                }
                CargarDatosFiltrados();
                
                // Auto-entrenamos para incorporar la nueva inyección de datos
                AgregarMensajeChat("⚙️ SISTEMA:", "Nueva carga XML asimilada. Expandiendo base de conocimiento...", Color.DarkOrange);
                await _motorIA.EntrenarModeloAsync((_) => { });
                AgregarMensajeChat("⚙️ SISTEMA:", "Conocimiento geográfico actualizado.", Color.Green);
            }
        }

        private void BtnBuscar_Click(object? sender, EventArgs e) => CargarDatosFiltrados();

        private void CargarDatosFiltrados()
        {
            string estacionFiltro = txtEstacion.Text.Trim(); string anioStr = txtAnio.Text.Trim();
            string connectionString = "Server=localhost,1433;Database=master;User Id=sa;Password=ClimaDocker2026!;TrustServerCertificate=True;";
            using (SqlConnection conexion = new(connectionString))
            {
                string query = "SELECT Estacion, Fecha, HumedadMax, HumedadMed, HumedadMin, TempMedia, LluviaMm FROM ClimaHistorico WHERE 1=1";
                SqlCommand cmd = new(query, conexion);
                if (!string.IsNullOrEmpty(estacionFiltro)) { query += " AND Estacion LIKE @Estacion"; cmd.Parameters.AddWithValue("@Estacion", $"%{estacionFiltro}%"); }
                if (int.TryParse(anioStr, out int anio)) { query += " AND YEAR(Fecha) = @Anio"; cmd.Parameters.AddWithValue("@Anio", anio); }
                cmd.CommandText = query + " ORDER BY Fecha ASC";

                SqlDataAdapter da = new(cmd); DataTable dt = new(); da.Fill(dt);
                dgvPercent.DataSource = dt;
                
                chartClima.Series["Temperatura Media (°C)"].Points.Clear();
                int salto = dt.Rows.Count > 500 ? dt.Rows.Count / 200 : 1; 
                int contador = 0;
                foreach (DataRow row in dt.Rows)
                {
                    if (row["Fecha"] != DBNull.Value && row["TempMedia"] != DBNull.Value)
                    {
                        if (contador++ % salto == 0) chartClima.Series["Temperatura Media (°C)"].Points.AddXY(Convert.ToDateTime(row["Fecha"]), Convert.ToDouble(row["TempMedia"]));
                    }
                }
            }
        }
    }
}