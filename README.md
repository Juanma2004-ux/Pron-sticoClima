# 🌦️ Pronóstico Clima IA — Sistema Autónomo con RLHF y ML.NET

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)](https://docs.microsoft.com/dotnet/csharp/)
[![ML.NET](https://img.shields.io/badge/ML.NET-Machine%20Learning-30B1FF?style=flat)](https://dotnet.microsoft.com/apps/machinelearning-ai/ml-dotnet)
[![Docker](https://img.shields.io/badge/Docker-SQL%20Server-2496ED?style=flat&logo=docker&logoColor=white)](https://www.docker.com/)
[![Build & Validate](https://github.com/Juanma2004-ux/PronosticoClima/actions/workflows/build-and-test.yml/badge.svg)](https://github.com/Juanma2004-ux/PronosticoClima/actions)

Aplicación de escritorio desarrollada en **.NET 10 (Windows Forms)** que integra **Machine Learning con ML.NET (LightGBM)**, aprendizaje por refuerzo con retroalimentación humana (**RLHF**), visualización interactiva de series temporales y almacenamiento escalable en **Microsoft SQL Server (Docker)** a partir de datos meteorológicos abiertos de Andalucía (**RAIF 2002–2026**).

---

## 🌟 Características Principales

- 🧠 **Motor Predictivo no Lineal (ML.NET + LightGBM)**: Entrena en paralelo modelos de regresión para estimar **Temperatura Media (°C)** y **Precipitaciones (mm)** considerando estación meteorológica, año, mes y humedad media.
- 💬 **Asistente IA con RLHF Continuo (Human-in-the-loop)**:
  - Chatbot integrado capaz de responder consultas climáticas para cualquier provincia o estación andaluza.
  - Re-entrenamiento automático dinámico al recibir retroalimentación humana (`Recompensa` o `Fallo: <valor>`).
  - Ponderación de pesos adaptativa para corregir sesgos y reforzar patrones válidos.
- 📁 **Ingesta Masiva de Datos XML con `SqlBulkCopy`**: Importa millones de registros diarios desde archivos XML de la RAIF (Red de Alerta e Información Fitosanitaria) de forma ultra-rápida.
- 📊 **Visualización de Datos y Gráficos**: Panel dividido con cuadrícula de datos (`DataGridView`) y gráficos dinámicos de evolución temporal (`MSChart`).
- 🐳 **Infraestructura con Docker Compose**: Servidor Microsoft SQL Server 2025 Express listo para desplegar con un solo comando.

---

## 🏗️ Arquitectura del Sistema

```mermaid
graph TD
    A[Archivos XML RAIF 2002-2026] -->|SqlBulkCopy Ingestion| B[(SQL Server 2025 en Docker)]
    B -->|Consultas Asíncronas| C[Form1 - Panel de Control WinForms]
    B -->|Dataset Histórico| D[MotorIA - ML.NET LightGBM]
    D -->|Inferencia / Predicciones| C
    C -->|Consultas y Feedback| E[Chatbot Interactivo]
    E -->|Refuerzo Positivo / Negativo| D
    D -->|Re-entrenamiento en Caliente| D
```

---

## 🚀 Requisitos Previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (o una instancia local de SQL Server)
- Windows 10/11 (para ejecutar la interfaz de Windows Forms)

---

## ⚙️ Puesta en Marcha

### 1. Iniciar la Base de Datos con Docker

Desde la carpeta `PronosticoClima/`:

```powershell
docker compose up -d
```

> **Nota:** La base de datos se desplegará en el puerto `1433` con usuario `sa` y contraseña `ClimaDocker2026!`. La tabla `ClimaHistorico` se creará automáticamente en la primera carga o mediante script.

### 2. Compilar y Ejecutar la Aplicación

Desde la raíz del proyecto:

```powershell
dotnet build PronosticoClima.slnx
dotnet run --project PronosticoClima/PronosticoClima.csproj
```

### 3. Carga Inicial de Datos

1. Haz clic en el botón **📁 Cargar XML**.
2. Selecciona cualquiera de los archivos XML de datos climáticos disponibles en `raif_climatico_2002_2026-1/` (por ejemplo, `Clim_Diario_2024.xml`).
3. El sistema importará los registros e iniciará el entrenamiento automático del modelo neuronal.

---

## 💬 Guía del Chatbot y RLHF (Aprendizaje Continuo)

Puedes interactuar con el chatbot desde la pestaña **"💬 Asistente IA (RLHF Continuo)"**:

| Tipo de Acción | Ejemplo de Comando / Pregunta | Comportamiento del Sistema |
| :--- | :--- | :--- |
| **Consulta Climática** | *"¿Qué temperatura hará en Sevilla en 2026?"* | Infiere el valor esperado usando el modelo entrenado de temperatura. |
| **Consulta de Lluvias** | *"¿Cuánta lluvia se prevé en Cádiz en 2026?"* | Infiere las precipitaciones estimadas en mm. |
| **Refuerzo Positivo** | `Recompensa` o `Premio` | Multiplica el peso del contexto reciente ($Peso = 200$) y re-entrena el modelo. |
| **Refuerzo Negativo** | `Fallo: el valor real es 28.5` | Asigna el valor corregido con alto peso y dispara el auto-ajuste del modelo. |

---

## 📂 Estructura del Proyecto

```text
├── .github/
│   └── workflows/
│       └── build-and-test.yml     # CI para compilación y validación automática
├── PronosticoClima/
│   ├── Form1.cs                   # Lógica de interfaz, filtros, gráficos e importador XML
│   ├── MotorIA.cs                 # Pipelines de entrenamiento ML.NET, LightGBM y motor RLHF
│   ├── Program.cs                 # Punto de entrada de la aplicación
│   ├── PronosticoClima.csproj     # Configuración y paquetes NuGet del proyecto
│   ├── docker-compose.yml         # Contenedor Docker para Microsoft SQL Server
│   ├── logo.ico                   # Icono de la aplicación
│   └── logo.png                   # Imagen de logotipo
├── raif_climatico_2002_2026-1/    # Dataset histórico anual en XML (Andalucía)
├── Descripcion_Campos.xml         # Metadatos del esquema XML de la RAIF
├── Identificacion_EstacionesClima.xml # Catálogo de estaciones meteorológicas
├── PronosticoClima.slnx           # Archivo de solución de Visual Studio / .NET
└── README.md                      # Documentación del proyecto
```

---

## 📦 Tecnologías Utilizadas

- **Lenguaje:** C# 13 / .NET 10.0 Windows Forms
- **Machine Learning:** Microsoft.ML, Microsoft.ML.LightGbm, Microsoft.ML.FastTree
- **Base de Datos:** Microsoft SQL Server 2025, Microsoft.Data.SqlClient, SqlBulkCopy
- **Visualización:** System.Windows.Forms.DataVisualization (MSChart)
- **Contenedores:** Docker & Docker Compose
- **Fuentes de Datos:** Red de Alerta e Información Fitosanitaria de Andalucía (RAIF - Open Data)

---

## 📄 Licencia

Este proyecto está bajo la Licencia MIT. Consulta el archivo `LICENSE` para más detalles.
