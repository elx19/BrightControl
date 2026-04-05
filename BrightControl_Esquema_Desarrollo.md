# BrightControl — Esquema de Desarrollo Completo

> App de control de brillo para Windows · C# · .NET 8 · WPF · DDC/CI

---

## 1. Visión del proyecto

BrightControl es una aplicación de escritorio para Windows que permite controlar el brillo de monitores físicos mediante el protocolo DDC/CI (Display Data Channel / Command Interface), sin depender de un backend remoto. Todo funciona localmente: detección de monitores, perfiles, automatización y hotkeys.

---

## 2. Arquitectura — Solución multi-proyecto

```
BrightControl.sln
├── BrightControl.UI/          ← WPF · MVVM · CommunityToolkit
├── BrightControl.Core/        ← Lógica de negocio · Servicios
├── BrightControl.Hardware/    ← DDC/CI · WinAPI · P/Invoke
└── BrightControl.Data/        ← Persistencia · JSON → SQLite
```

Cada proyecto compila de forma independiente. Esto permite, en el futuro, añadir una CLI o una API sin tocar la UI.

---

## 3. Stack tecnológico

| Capa | Tecnología | Razón |
|---|---|---|
| Lenguaje | C# 12 / .NET 8 | LTS, rendimiento, ecosistema |
| UI | WPF + MVVM | Control nativo Windows, madurez |
| MVVM helpers | CommunityToolkit.Mvvm ≥ 8.3 | Reduce boilerplate a cero |
| System Tray | H.NotifyIcon.Wpf ≥ 2.1 | Soporte moderno .NET 8 |
| Persistencia v1 | System.Text.Json (built-in) | Sin dependencias extra |
| Persistencia v2 | Microsoft.Data.Sqlite + Dapper | Migración limpia en Fase 3 |
| WinAPI | dxva2.dll + user32.dll | Control físico DDC/CI |

---

## 4. Módulos principales

### 4.1 BrightControl.Hardware

#### NativeMethods.cs — Firmas P/Invoke completas

```csharp
using System.Runtime.InteropServices;

public static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    public delegate bool MonitorEnumProc(
        IntPtr hMonitor, IntPtr hdcMonitor,
        ref RECT lprcMonitor, IntPtr dwData);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    // user32.dll
    [DllImport("user32.dll")]
    public static extern bool EnumDisplayMonitors(
        IntPtr hdc, IntPtr lprcClip,
        MonitorEnumProc lpfnEnum, IntPtr dwData);

    // dxva2.dll
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetPhysicalMonitorsFromHMONITOR(
        IntPtr hMonitor, uint dwPhysicalMonitorArraySize,
        [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(
        IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetMonitorBrightness(
        IntPtr hPhysicalMonitor,
        out uint pdwMinimumBrightness,
        out uint pdwCurrentBrightness,
        out uint pdwMaximumBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool SetMonitorBrightness(
        IntPtr hPhysicalMonitor, uint dwNewBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool DestroyPhysicalMonitors(
        uint dwPhysicalMonitorArraySize,
        [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);
}
```

#### BrightnessController.cs — Flujo correcto de handles

```csharp
public class BrightnessController : IDisposable
{
    // PASO 1: HMONITOR lógico → Physical Monitor handle
    // PASO 2: Leer rango real del monitor (min/max varía por fabricante)
    // PASO 3: Normalizar valor (0-100) al rango real
    // PASO 4: Aplicar con SetMonitorBrightness
    // PASO 5: DestroyPhysicalMonitors en Dispose()

    public bool TrySetBrightness(IntPtr hMonitor, int percent)
    {
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count))
            return false;

        var physMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(
                hMonitor, count, physMonitors))
            return false;

        try
        {
            var h = physMonitors[0].hPhysicalMonitor;
            NativeMethods.GetMonitorBrightness(h, out uint min, out _, out uint max);
            uint value = (uint)(min + (max - min) * percent / 100.0);
            return NativeMethods.SetMonitorBrightness(h, value);
        }
        finally
        {
            NativeMethods.DestroyPhysicalMonitors(count, physMonitors);
        }
    }
}
```

#### MonitorDetector.cs

```csharp
public class MonitorDetector
{
    public List<MonitorInfo> Detect()
    {
        var result = new List<MonitorInfo>();

        NativeMethods.EnumDisplayMonitors(
            IntPtr.Zero, IntPtr.Zero,
            (hMonitor, _, ref _, _) =>
            {
                bool ddcci = TryGetDdcciSupport(hMonitor, out string name);
                result.Add(new MonitorInfo
                {
                    Handle = hMonitor,
                    Name = name,
                    SupportsDdcCi = ddcci
                });
                return true;
            },
            IntPtr.Zero);

        return result;
    }
}
```

---

### 4.2 BrightControl.Core

#### MonitorInfo.cs — Modelo

```csharp
public class MonitorInfo
{
    public IntPtr Handle { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool SupportsDdcCi { get; set; }
    public bool IsLaptopInternal { get; set; }  // usar WMI si true
    public int CurrentBrightness { get; set; }
}
```

#### MonitorManager.cs

```csharp
public class MonitorManager
{
    private readonly MonitorDetector _detector;
    private readonly BrightnessController _controller;

    public IReadOnlyList<MonitorInfo> Monitors { get; private set; } = [];

    public void Refresh() =>
        Monitors = _detector.Detect().AsReadOnly();

    public void SetAll(int brightness)
    {
        foreach (var m in Monitors.Where(m => m.SupportsDdcCi))
            _controller.TrySetBrightness(m.Handle, brightness);
    }

    public void Set(MonitorInfo monitor, int brightness) =>
        _controller.TrySetBrightness(monitor.Handle, brightness);
}
```

#### AutoBrightnessService.cs — Con PeriodicTimer (.NET 8)

```csharp
public class AutoBrightnessService(MonitorManager manager)
{
    private readonly PeriodicTimer _timer = new(TimeSpan.FromMinutes(5));

    public async Task RunAsync(CancellationToken ct)
    {
        while (await _timer.WaitForNextTickAsync(ct))
            ApplyByTime();
    }

    private void ApplyByTime()
    {
        var hour = DateTime.Now.Hour;
        int brightness = hour switch
        {
            >= 7 and < 12  => 90,   // Mañana
            >= 12 and < 17 => 80,   // Tarde
            >= 17 and < 20 => 60,   // Atardecer
            _              => 30,   // Noche
        };
        manager.SetAll(brightness);
    }
}
```

#### HotkeyService.cs

```csharp
public class HotkeyService : IDisposable
{
    // Ctrl + Alt + ↑  → subir brillo 10%
    // Ctrl + Alt + ↓  → bajar brillo 10%

    private const int MOD_CONTROL = 0x0002;
    private const int MOD_ALT     = 0x0001;
    private const int VK_UP       = 0x26;
    private const int VK_DOWN     = 0x28;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(
        IntPtr hWnd, int id, int fsModifiers, int vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public void Register(IntPtr hwnd)
    {
        RegisterHotKey(hwnd, 1, MOD_CONTROL | MOD_ALT, VK_UP);
        RegisterHotKey(hwnd, 2, MOD_CONTROL | MOD_ALT, VK_DOWN);
    }
}
```

---

### 4.3 BrightControl.UI (WPF — MVVM)

#### MonitorViewModel.cs — Con CommunityToolkit

```csharp
public partial class MonitorViewModel : ObservableObject
{
    private readonly MonitorManager _manager;
    private readonly MonitorInfo _monitor;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BrightnessLabel))]
    private int brightness;

    public string BrightnessLabel => $"{Brightness}%";

    partial void OnBrightnessChanged(int value) =>
        _manager.Set(_monitor, value);

    [RelayCommand]
    private void ResetToDefault() => Brightness = 80;
}
```

#### MainViewModel.cs

```csharp
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<MonitorViewModel> monitors = [];

    [ObservableProperty]
    private int globalBrightness = 80;

    partial void OnGlobalBrightnessChanged(int value)
    {
        foreach (var m in Monitors)
            m.Brightness = value;
    }

    [RelayCommand]
    private void Refresh() { /* redetectar monitores */ }

    [RelayCommand]
    private void ApplyProfile(Profile profile)
    {
        GlobalBrightness = profile.GlobalBrightness;
        // aplicar por monitor si el perfil lo define
    }
}
```

---

### 4.4 BrightControl.Data

#### Modelos de persistencia

```csharp
public class Profile
{
    public string Name { get; set; } = string.Empty;
    public int GlobalBrightness { get; set; }
    public Dictionary<string, int> PerMonitor { get; set; } = [];
}

public class AppSettings
{
    public bool StartWithWindows { get; set; }
    public bool MinimizeToTray { get; set; }
    public bool AutoBrightness { get; set; }
    public string ActiveProfileName { get; set; } = "Default";
}
```

#### JSON — Fase 1 y 2

```json
{
  "profiles": [
    {
      "name": "Day",
      "globalBrightness": 85,
      "perMonitor": { "DELL U2720Q": 90, "LG 27UK850": 80 }
    },
    {
      "name": "Night",
      "globalBrightness": 30,
      "perMonitor": {}
    },
    {
      "name": "Gaming",
      "globalBrightness": 100,
      "perMonitor": {}
    }
  ],
  "settings": {
    "startWithWindows": true,
    "minimizeToTray": true,
    "autoBrightness": false,
    "activeProfileName": "Day"
  }
}
```

Ubicación del archivo:

```
C:\Users\{usuario}\AppData\Local\BrightControl\config.json
```

#### IProfileRepository.cs — Interfaz para facilitar migración

```csharp
public interface IProfileRepository
{
    Task<List<Profile>> GetAllAsync();
    Task SaveAsync(Profile profile);
    Task DeleteAsync(string name);
}

// Implementación JSON para Fase 1:
public class JsonProfileRepository : IProfileRepository { ... }

// Implementación SQLite para Fase 3 (mismo contrato):
public class SqliteProfileRepository : IProfileRepository { ... }
```

---

## 5. Flujo WinAPI — Orden obligatorio

Este es el punto más crítico de la app. El flujo correcto es:

```
EnumDisplayMonitors()          ← HMONITOR lógico (ID virtual del SO)
        ↓
GetNumberOfPhysicalMonitors()  ← cuántos monitores físicos hay
        ↓
GetPhysicalMonitorsFromHMONITOR()  ← handle físico DDC/CI
        ↓
GetMonitorBrightness()         ← leer rango real (min/max)
        ↓
SetMonitorBrightness()         ← aplicar brillo normalizado
        ↓
DestroyPhysicalMonitors()      ← liberar handles (obligatorio)
```

### Casos de fallo que debes manejar

| Caso | Causa | Solución |
|---|---|---|
| Monitor sin DDC/CI | TV, monitor antiguo, KVM | Marcar como "no soportado", ocultar slider |
| Cable HDMI pasivo | Adaptador bloquea DDC/CI | Detectar con GetPhysicalMonitors = 0 |
| Pantalla interna laptop | No usa DDC/CI | Usar WMI (WmiMonitorBrightness) |
| Monitor apagado | Handle inválido | Try/catch + log, no crash |

---

## 6. Roadmap — Fases de desarrollo

### Fase 1 — MVP funcional (~2–3 días)

- [ ] NativeMethods completo con todos los P/Invoke
- [ ] MonitorDetector + BrightnessController con flujo correcto
- [ ] MainWindow con slider por monitor + slider global
- [ ] MonitorViewModel con ObservableProperty
- [ ] ProfileRepository en JSON (guardar/cargar)
- [ ] Filtrar monitores sin DDC/CI (mostrar advertencia)

### Fase 2 — Multi-monitor + System Tray (~2 días)

- [ ] Lista dinámica de monitores (rescan al conectar/desconectar)
- [ ] H.NotifyIcon — icono en bandeja + menú contextual
- [ ] ShutdownMode = OnExplicitShutdown (no cerrar al cerrar ventana)
- [ ] Perfiles nombrados (Day / Night / Gaming)
- [ ] Aplicar perfil desde el tray

### Fase 3 — Automatización (~2 días)

- [ ] AutoBrightnessService con PeriodicTimer
- [ ] Reglas por hora y día de semana (configurable)
- [ ] HotkeyService — Ctrl+Alt+↑↓ global
- [ ] Inicio con Windows (clave de registro o Task Scheduler)
- [ ] Migración opcional JSON → SQLite

### Fase 4 — UI moderna + distribución (~3–4 días)

- [ ] Rediseño estilo Windows 11 (WinUI 3 / Fluent / Mica)
- [ ] Animaciones en sliders y transiciones
- [ ] Instalador MSIX o Inno Setup
- [ ] Firma de código (self-signed o EV certificate)
- [ ] Publicar en GitHub Releases
- [ ] Publicar en Microsoft Store

---

## 7. Limitaciones conocidas

| Limitación | Impacto | Workaround |
|---|---|---|
| Monitores sin DDC/CI | No se pueden controlar | Indicar en UI, no es un bug |
| Cables HDMI pasivos | Bloquean DDC aunque el monitor lo soporte | Documentar en README |
| Pantallas de laptop | DDC/CI no funciona | Usar WMI (WmiMonitorBrightness) |
| Algunos monitores tienen rangos distintos | Ej. 0–100 vs 10–90 | GetMonitorBrightness normaliza esto |
| Windows 11 a veces rompe DDC/CI | Bug conocido del OS | Reiniciar servicio de monitor en Settings |

---

## 8. Estrategias de monetización — App gratuita

### 8.1 GitHub Sponsors (recomendado como punto de partida)

Es la vía más directa y con menos fricción. GitHub no cobra fees en pagos personales, lo que significa el 100% va al developer. El developer Caleb Porzio llegó a $100k/año combinando GitHub Sponsors con la técnica "Sponsorware".

**Cómo implementarlo:**

1. Publicar BrightControl como open source en GitHub
2. Activar GitHub Sponsors en el perfil
3. Crear tiers: $3/mes (café), $10/mes (supporter), $25/mes (acceso anticipado a features)
4. Añadir botón Sponsor en el README

**Expectativa realista para una app de este tipo:** $50–$300/mes con 500–2.000 usuarios activos.

---

### 8.2 Open Core — Versión Free + Pro

Mantener el core open source y cobrar por features avanzadas con una licencia diferente.

| Feature | Free (open source) | Pro ($5–8 pago único) |
|---|---|---|
| Control básico de brillo | ✓ | ✓ |
| Multi-monitor | ✓ | ✓ |
| Perfiles | 3 perfiles | Ilimitados |
| Hotkeys | Fijos | Personalizables |
| Auto-brightness | Solo por hora | Por hora + luz ambiental + app activa |
| Temas UI | 1 | Varios |
| Prioridad en soporte | — | ✓ |

**Pago único vs suscripción:** Para una app de utilidad, pago único de $5–8 convierte mucho mejor que suscripción mensual. Los usuarios de apps de escritorio detestan las suscripciones para utilidades.

---

### 8.3 Ko-fi / Buy Me a Coffee

Más informal que GitHub Sponsors, pero muy efectivo para apps con audiencia técnica que no está en GitHub.

- Añadir botón "Buy me a coffee" en el README y dentro de la app (en About)
- Pago único, sin compromiso
- Ko-fi cobra 0% en plan gratuito

**Expectativa:** $20–$100/mes pasivos con buena visibilidad.

---

### 8.4 Microsoft Store (distribución + visibilidad)

Publicar en la Store tiene dos beneficios: visibilidad orgánica y la opción de usar el sistema de compras integrado de Microsoft para el modelo Pro.

- Precio en Store: $0 (free) con IAP para Pro
- Microsoft cobra 15% en las primeras ventas hasta $1M/año
- La Store indexa en Bing y el buscador de Windows, lo que da descargas sin anunciar

**Requisito:** Firma de código y empaquetado MSIX (Fase 4).

---

### 8.5 Sponsorware — Técnica avanzada

Publicar features nuevas primero solo para sponsors, y liberarlas al público general cuando se alcanza un umbral de patrocinadores. Ejemplo: "La auto-brightness por sensor de luz se libera al público cuando lleguemos a 50 sponsors mensuales."

Esto crea urgencia, premia a los early adopters y da un objetivo concreto a la comunidad.

---

### 8.6 Estrategia recomendada por fases

```
Fase 1–2 (MVP publicado):
  → GitHub open source + Ko-fi en README
  → Objetivo: primeros 100 usuarios

Fase 3 (app estable):
  → Activar GitHub Sponsors con tiers
  → Publicar en Microsoft Store (gratis)
  → Objetivo: 500 usuarios, $50–100/mes

Fase 4 (UI moderna):
  → Lanzar versión Pro ($5–8 pago único)
  → Open Core: core gratis, features avanzadas de pago
  → Objetivo: $200–600/mes pasivos
```

---

### 8.7 Qué NO hacer

- **Anuncios dentro de la app:** Para una utilidad de escritorio que la gente usa todo el día, los anuncios destruyen la experiencia y generan reviews negativas. No vale la pena.
- **Suscripción mensual:** La propuesta de valor de BrightControl no justifica un cargo recurrente. Pago único o donación voluntaria.
- **SDKs que "monetizan en background":** Soluciones como PacketSDK o similares que usan los permisos de red del usuario para generar ingresos pasivos. Son legalmente grises y destruyen la confianza si se descubren.
- **Paywall demasiado agresivo:** Si la versión gratuita es tan limitada que no tiene valor real, nadie la recomienda y el funnel se rompe.

---

## 9. Estructura de archivos del proyecto

```
BrightControl/
├── BrightControl.sln
│
├── BrightControl.UI/
│   ├── Views/
│   │   ├── MainWindow.xaml
│   │   └── SettingsWindow.xaml
│   ├── ViewModels/
│   │   ├── MainViewModel.cs
│   │   ├── MonitorViewModel.cs
│   │   └── SettingsViewModel.cs
│   ├── Resources/
│   │   └── Styles.xaml
│   └── App.xaml
│
├── BrightControl.Core/
│   ├── Services/
│   │   ├── MonitorManager.cs
│   │   ├── AutoBrightnessService.cs
│   │   ├── HotkeyService.cs
│   │   └── ProfileService.cs
│   └── Models/
│       ├── MonitorInfo.cs
│       └── Profile.cs
│
├── BrightControl.Hardware/
│   ├── NativeMethods.cs
│   ├── MonitorDetector.cs
│   ├── BrightnessController.cs
│   └── PhysicalMonitorHelper.cs
│
├── BrightControl.Data/
│   ├── Interfaces/
│   │   ├── IProfileRepository.cs
│   │   └── ISettingsRepository.cs
│   ├── Json/
│   │   ├── JsonProfileRepository.cs
│   │   └── JsonSettingsRepository.cs
│   └── Sqlite/          ← Fase 3
│       ├── SqliteProfileRepository.cs
│       └── SqliteSettingsRepository.cs
│
└── README.md
```

---

## 10. Dependencias NuGet — Resumen

| Paquete | Versión | Fase | Uso |
|---|---|---|---|
| CommunityToolkit.Mvvm | ≥ 8.3 | MVP | MVVM sin boilerplate |
| H.NotifyIcon.Wpf | ≥ 2.1 | Fase 2 | System Tray moderno |
| Microsoft.Data.Sqlite | ≥ 8.0 | Fase 3 | Base de datos local |
| Dapper | ≥ 2.1 | Fase 3 | Micro-ORM para SQLite |

`System.Text.Json` viene integrado en .NET 8, no requiere instalación.

---

*BrightControl — Esquema v1.0 · Generado con asistencia de Claude*
