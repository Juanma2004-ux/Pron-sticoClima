using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.LightGbm;

namespace PronosticoClima
{
    public class ClimaInput
    {
        public string Estacion { get; set; } = "";
        public float Anio { get; set; }
        public float Mes { get; set; }
        public float HumedadMed { get; set; }
        public float TempMedia { get; set; }
        public float LluviaMm { get; set; }
        public float Peso { get; set; } = 1f; 
    }

    public class ClimaPrediction
    {
        [ColumnName("Score")] public float ValorPredicho { get; set; }
    }

    public partial class MotorIA
    {
        private PredictionEngine<ClimaInput, ClimaPrediction>? _predictorTemp;
        private PredictionEngine<ClimaInput, ClimaPrediction>? _predictorLluvia;
        
        private readonly string _connectionString = "Server=localhost,1433;Database=master;User Id=sa;Password=ClimaDocker2026!;TrustServerCertificate=True;";

        private readonly List<ClimaInput> _datosRefuerzoHumano = [];
        private ClimaInput? _ultimoContextoEvaluado = null;
        private bool _ultimaPrediccionFueLluvia = false; 

        public bool EstaEntrenado => _predictorTemp != null && _predictorLluvia != null;

        public async Task<string> EntrenarModeloAsync(Action<string> onLogUpdate)
        {
            List<ClimaInput> listaDatos = [];

            using (SqlConnection conexion = new(_connectionString))
            {
                conexion.Open();
                string query = "SELECT Estacion, YEAR(Fecha) as Anio, MONTH(Fecha) as Mes, HumedadMed, TempMedia, LluviaMm FROM ClimaHistorico WHERE TempMedia IS NOT NULL AND Fecha IS NOT NULL";
                using SqlCommand cmd = new(query, conexion);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    listaDatos.Add(new ClimaInput
                    {
                        Estacion = reader["Estacion"]?.ToString() ?? "Desconocida",
                        Anio = reader["Anio"] != DBNull.Value ? Convert.ToSingle(reader["Anio"]) : 2020f,
                        Mes = reader["Mes"] != DBNull.Value ? Convert.ToSingle(reader["Mes"]) : 6f,
                        HumedadMed = reader["HumedadMed"] != DBNull.Value ? Convert.ToSingle(reader["HumedadMed"]) : 60f,
                        TempMedia = reader["TempMedia"] != DBNull.Value ? Convert.ToSingle(reader["TempMedia"]) : 20f,
                        LluviaMm = reader["LluviaMm"] != DBNull.Value ? Convert.ToSingle(reader["LluviaMm"]) : 0f,
                        Peso = 1f
                    });
                }
            }

            if (_datosRefuerzoHumano.Count != 0)
            {
                listaDatos.AddRange(_datosRefuerzoHumano);
            }

            if (listaDatos.Count < 10) return "ERROR";

            await Task.Run(async () => 
            {
                MLContext mlContext = new(seed: 0);

                IDataView datosTraining = mlContext.Data.LoadFromEnumerable(listaDatos);

                var optionsTemp = new LightGbmRegressionTrainer.Options
                {
                    LabelColumnName = "Label",
                    FeatureColumnName = "Features",
                    ExampleWeightColumnName = nameof(ClimaInput.Peso),
                    MinimumExampleCountPerLeaf = 1, 
                    LearningRate = 0.2 
                };

                var optionsLluvia = new LightGbmRegressionTrainer.Options
                {
                    LabelColumnName = "Label",
                    FeatureColumnName = "Features",
                    ExampleWeightColumnName = nameof(ClimaInput.Peso),
                    MinimumExampleCountPerLeaf = 1,
                    LearningRate = 0.2
                };

                var pipelineTemp = mlContext.Transforms.Categorical.OneHotEncoding("EstacionEncoded", nameof(ClimaInput.Estacion))
                    .Append(mlContext.Transforms.Concatenate("Features", "EstacionEncoded", nameof(ClimaInput.Anio), nameof(ClimaInput.Mes), nameof(ClimaInput.HumedadMed)))
                    .Append(mlContext.Transforms.CopyColumns("Label", nameof(ClimaInput.TempMedia)))
                    .Append(mlContext.Regression.Trainers.LightGbm(optionsTemp));

                var pipelineLluvia = mlContext.Transforms.Categorical.OneHotEncoding("EstacionEncoded", nameof(ClimaInput.Estacion))
                    .Append(mlContext.Transforms.Concatenate("Features", "EstacionEncoded", nameof(ClimaInput.Anio), nameof(ClimaInput.Mes)))
                    .Append(mlContext.Transforms.CopyColumns("Label", nameof(ClimaInput.LluviaMm)))
                    .Append(mlContext.Regression.Trainers.LightGbm(optionsLluvia));

                var tareaTemp = Task.Run(() => pipelineTemp.Fit(datosTraining));
                var tareaLluvia = Task.Run(() => pipelineLluvia.Fit(datosTraining));

                await Task.WhenAll(tareaTemp, tareaLluvia);

                var nuevoPredictorTemp = mlContext.Model.CreatePredictionEngine<ClimaInput, ClimaPrediction>(tareaTemp.Result);
                var nuevoPredictorLluvia = mlContext.Model.CreatePredictionEngine<ClimaInput, ClimaPrediction>(tareaLluvia.Result);

                Interlocked.Exchange(ref _predictorTemp, nuevoPredictorTemp);
                Interlocked.Exchange(ref _predictorLluvia, nuevoPredictorLluvia);
            });

            return "OK";
        }

        public string ProcesarConsultaChatbot(string texto)
        {
            texto = texto.ToLower();

            // 1. GESTIÓN DE RECOMPENSA (Refuerzo Positivo)
            if (texto.StartsWith("recompensa") || texto.StartsWith("acierto") || texto.StartsWith("premio"))
            {
                if (_ultimoContextoEvaluado == null) return "No tengo contexto de ninguna predicción para recompensar.";
                
                // Le damos un peso masivo para que blinde este patrón como correcto
                _ultimoContextoEvaluado.Peso = 200f; 
                _datosRefuerzoHumano.Add(_ultimoContextoEvaluado);
                _ultimoContextoEvaluado = null; 
                
                return "¡Gracias! Recompensa recibida. Blindando estas conexiones sinápticas...";
            }

            // 2. GESTIÓN DE CASTIGO (Refuerzo Negativo)
            if (texto.StartsWith("fallo:") || texto.StartsWith("error:"))
            {
                if (_ultimoContextoEvaluado == null) return "No tengo contexto de predicción reciente para castigar.";
                
                Match matchCorreccion = MyRegex().Match(texto);
                if (matchCorreccion.Success)
                {
                    float valorCorrecto = float.Parse(matchCorreccion.Value, System.Globalization.CultureInfo.InvariantCulture);
                    
                    if (_ultimaPrediccionFueLluvia) _ultimoContextoEvaluado.LluviaMm = valorCorrecto;
                    else _ultimoContextoEvaluado.TempMedia = valorCorrecto;
                    
                    _ultimoContextoEvaluado.Peso = 200f; 
                    _datosRefuerzoHumano.Add(_ultimoContextoEvaluado);
                    _ultimoContextoEvaluado = null; 
                    
                    return $"Castigo recibido. Valor real registrado ({valorCorrecto}). Forzando corrección matemática...";
                }
                return "Formato inválido. Usa: 'Fallo: el valor real es 25.5'";
            }

            if (!EstaEntrenado) return "Mis sistemas se están compilando o no hay datos históricos. Por favor, espera.";

            // 3. PREDICCIÓN NORMAL
            string[] localidades = { "cádiz", "cadiz", "sevilla", "rota", "málaga", "malaga", "huelva", "almería", "almeria", "jaén", "jaen", "córdoba", "cordoba", "granada" };
            string localidadDetectada = localidades.FirstOrDefault(loc => texto.Contains(loc)) ?? "Andalucía (General)";
            
            Match matchAnio = MyRegex1().Match(texto);
            int anioObjetivo = matchAnio.Success ? int.Parse(matchAnio.Value) : DateTime.Now.Year;

            bool pideLluvia = texto.Contains("lluvia") || texto.Contains("llover") || texto.Contains("precipitación");

            _ultimoContextoEvaluado = new ClimaInput { 
                Estacion = localidadDetectada.ToUpper(), Anio = anioObjetivo, Mes = 6f, HumedadMed = 60f 
            };

            var predTemp = _predictorTemp!.Predict(_ultimoContextoEvaluado);
            var predLluvia = _predictorLluvia!.Predict(_ultimoContextoEvaluado);
            
            _ultimoContextoEvaluado.TempMedia = predTemp.ValorPredicho;
            _ultimoContextoEvaluado.LluviaMm = Math.Max(0, predLluvia.ValorPredicho);

            if (pideLluvia)
            {
                _ultimaPrediccionFueLluvia = true;
                return $"[ANÁLISIS ML]: Para {localidadDetectada.ToUpper()} en {anioObjetivo}, estimo {_ultimoContextoEvaluado.LluviaMm:F2} mm de lluvia.";
            }
            else
            {
                _ultimaPrediccionFueLluvia = false;
                return $"[ANÁLISIS ML]: Para {localidadDetectada.ToUpper()} en {anioObjetivo}, estimo {_ultimoContextoEvaluado.TempMedia:F2} °C.";
            }
        }

        [GeneratedRegex(@"\d+(\.\d+)?")] private static partial Regex MyRegex();
        [GeneratedRegex(@"\b20[2-9][0-9]\b")] private static partial Regex MyRegex1();
    }
}