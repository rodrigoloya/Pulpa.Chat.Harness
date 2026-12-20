# Pulpa.Chat.Harness

Pulpa.Chat.Harness is a clean Blazor project template for starting new .NET 10 Blazor applications. It combines Blazorise with the Tailwind CSS provider and provides a lightweight foundation for building modern chat experiences.

The layout is currently in progress. The goal is to evolve it into a trending chat application structure, with modern chat-focused navigation, conversations, and messaging UI patterns.

## Technology stack

- **Blazor** with the .NET 10 web SDK
- **Blazorise 2.4.5** for reusable UI components
- **Blazorise.Tailwind** for Blazorise Tailwind integration
- **Font Awesome** icons
- **Tailwind CSS 4** for utility-first styling
- **Unofficial Tailwind CSS for Visual Studio** for CSS building and watching

## Tailwind CSS workflow

The project includes the `tailwind.extension.json` configuration, which watches `tailwind.css` and compiles it to `wwwroot/app.css` automatically while developing in Visual Studio.

You do not need to download or install Node.js and you do not need to install any additional Tailwind or CSS-watching extension. Use the **Unofficial Tailwind CSS** extension for Visual Studio, open the solution, and run the application. The extension performs the Tailwind watch/build integration for you.

## Getting started

### Prerequisites

- .NET 10 SDK
- Visual Studio 2026 or a compatible development environment
- The Visual Studio extension **Unofficial Tailwind CSS** (for automatic CSS watch/build support)

### Run locally

```powershell
dotnet restore
dotnet run --project .\Pulpa.Chat.Harness.Web\Pulpa.Chat.Harness.Web\Pulpa.Chat.Harness.Web.csproj
```

When Visual Studio is running with the Unofficial Tailwind CSS extension enabled, changes to Tailwind classes or `tailwind.css` are detected and `wwwroot/app.css` is regenerated automatically.

## Project structure

- `Pulpa.Chat.Harness.Web/` - Blazor server project
- `Pulpa.Chat.Harness.Web.Client/` - Blazor WebAssembly client project
- `tailwind.css` - Tailwind CSS source file
- `wwwroot/app.css` - Generated Tailwind CSS output
- `tailwind.extension.json` - Visual Studio Tailwind extension configuration
