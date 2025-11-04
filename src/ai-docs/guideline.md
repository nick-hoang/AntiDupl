# AntiDupl.NET Project Guidelines for AI Agents

This document provides guidelines for AI agents to understand and contribute to the AntiDupl.NET project.

## 1. Project Overview

AntiDupl.NET is a program to find and display duplicate images. It has a core engine written in C++ for performance-critical tasks and .NET front-ends for the user interface.

The project is structured as a Visual Studio solution (`AntiDupl.sln`) with the following key components:

-   **`AntiDupl/`**: The core engine written in C++. It handles image processing, comparison, and search algorithms.
-   **`AntiDupl.NET.Core/`**: A .NET 6 library that acts as a wrapper around the native C++ core. It uses P/Invoke (`DllImport`) to call functions from the C++ DLL. This is the bridge between the native code and the managed .NET applications.
-   **`AntiDupl.NET.WinForms/`**: A GUI front-end built with Windows Forms.
-   **`AntiDupl.NET.WPF/`**: A more modern GUI front-end built with WPF (Windows Presentation Foundation), following an MVVM (Model-View-ViewModel) pattern.

## 2. Technologies and Dependencies

### C++ Core (`AntiDupl/`)

-   **Language**: C++
-   **Package Manager**: `vcpkg` is used for managing native dependencies. The configuration is in `vcpkg.json`.
-   **Key Dependencies**:
    -   `libjpeg-turbo`: For JPEG image handling.
    -   `openjpeg`: For JPEG 2000 support.
    -   `libwebp`: For WebP image support.
    -   `libheif`, `libavif`, `libjxl`: For modern image formats.
    -   `simd`: For performance optimizations using SIMD instructions.

### .NET Components

-   **Framework**: .NET 6.0
-   **Languages**: C#
-   **UI Frameworks**:
    -   Windows Forms (`AntiDupl.NET.WinForms`)
    -   WPF (`AntiDupl.NET.WPF`)
-   **Key Dependencies**: Dependencies are managed via NuGet, as defined in the `.csproj` files. The WPF project also uses `TinyIoC` for dependency injection.

## 3. Coding Conventions

Adherence to existing coding styles is critical. Analyze the surrounding code before making changes.

### C# Style (`.Core`, `.WinForms`, `.WPF`)

-   **Naming**:
    -   Use `PascalCase` for classes, methods, properties, and enums.
    -   Use `camelCase` for local variables.
    -   Private fields are often prefixed with `m_` (e.g., `m_handle`).
-   **Formatting**:
    -   Braces (`{}`) are placed on a new line (Allman style).
    -   Use 4 spaces for indentation, not tabs.
-   **P/Invoke**: The `AntiDupl.NET.Core` project heavily uses `[DllImport]` to interface with the C++ DLL. Pay close attention to data types, marshalling (`Marshal`), and memory management (`GCHandle`) when working with this layer. Unsafe code (`AllowUnsafeBlocks`) is enabled for performance-critical interop.
-   **WPF**: The WPF project uses the MVVM pattern.
    -   **Views**: XAML files in the `View/` directory.
    -   **ViewModels**: C# classes in the `ViewModel/` directory.
    -   **Models**: C# classes in the `Model/` directory.
    -   Dependency Injection is handled by `TinyIoC`.

### C++ Style (`AntiDupl/`)

-   **Naming**:
    -   Classes are prefixed with `T` (e.g., `TEngine`).
    -   Member variables are often prefixed with `m_p` for pointers (e.g., `m_pStatus`) or `_` (e.g., `_userPath`).
    -   Namespaces are used (`ad`).
-   **Formatting**:
    -   Follow the existing brace and indentation style.
-   **Memory Management**: The code uses raw pointers. Be mindful of object ownership and memory leaks.

## 4. How to Build the Project

-   The project is a Visual Studio solution (`.sln`). It should be built using Visual Studio or `msbuild`.
-   Ensure that the C++ dependencies are installed via `vcpkg` before building.
-   The build output is configured to go into the `bin/` directory at the solution level.

## 5. Making Changes

1.  **Identify the right layer**:
    -   For core image processing or algorithm changes, modify the C++ `AntiDupl/` project.
    -   To expose new core features to the UI, update the C# wrapper in `AntiDupl.NET.Core/`.
    -   For UI-only changes, modify the appropriate `AntiDupl.NET.WinForms/` or `AntiDupl.NET.WPF/` project.
2.  **Maintain consistency**: If you add a feature that impacts the UI, it should ideally be implemented in both the WinForms and WPF applications.
3.  **Follow conventions**: Do not introduce new coding styles or libraries without a strong justification. Match the patterns and style of the existing code.
4.  **Testing**: The project currently lacks an automated test suite. All changes must be manually tested to ensure they do not break existing functionality.

## 6. Committing and Pull Requests

-   Commit messages should be clear and concise.
-   Explain the "why" of the change, not just the "what".
-   Ensure the project builds and runs before committing.
