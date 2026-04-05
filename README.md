# 🔆 BrightControl

BrightControl es una aplicación de escritorio moderna y ligera para Windows que te permite controlar el brillo de tus monitores físicos directamente desde el sistema, utilizando el protocolo DDC/CI.

![BrightControl UI](https://raw.githubusercontent.com/username/BrightControl/main/assets/preview.png)

## ✨ Características

- **Control Individual y Global:** Ajusta el brillo de cada monitor por separado o de todos a la vez.
- **Protocolo DDC/CI:** Comunicación directa con el hardware del monitor (sin capas de software).
- **Brillo Automático:** Reglas inteligentes para ajustar el brillo según la hora del día.
- **Perfiles Personalizados:** Crea perfiles para "Día", "Noche" o "Gaming" y cámbialos al instante.
- **Modo Claro/Oscuro:** Interfaz adaptable al estilo de tu sistema.
- **Atajos de Teclado Globales:** Controla el brillo con `Ctrl + Alt + Flechas` desde cualquier aplicación.
- **Minimizar al Tray:** Funciona discretamente en segundo plano.

## 🚀 Instalación

1. Descarga el último ejecutable desde [Releases](https://github.com/username/BrightControl/releases).
2. Ejecuta `BrightControl.exe`.
3. (Opcional) Activa "Iniciar con Windows" en la pestaña de Ajustes.

## 🛠️ Stack Tecnológico

- **Lenguaje:** C# 12 / .NET 8
- **UI:** WPF con arquitectura MVVM
- **Helpers:** CommunityToolkit.Mvvm
- **Hardware:** Dxva2.dll & User32.dll (P/Invoke)
- **Persistencia:** System.Text.Json

## 📂 Estructura del Proyecto

- `BrightControl.UI`: Interfaz de usuario y ViewModels.
- `BrightControl.Core`: Lógica de negocio y servicios.
- `BrightControl.Hardware`: Capa de abstracción de WinAPI y DDC/CI.
- `BrightControl.Data`: Persistencia de configuraciones y perfiles.

## 🤝 Contribuciones

¡Las contribuciones son bienvenidas! Si encuentras un bug o tienes una idea para una mejora, por favor abre un Issue o un Pull Request.

## 📄 Licencia

Este proyecto está bajo la Licencia MIT. Consulta el archivo `LICENSE` para más detalles.

---
Desarrollado con ❤️ para usuarios de multi-monitor.
