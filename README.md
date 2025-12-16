# Stop On First Build Error 2026

A Visual Studio 2026 extension that stops a solution build immediately after a project fails to build. This saves time by not continuing to build projects that depend on the failed project.

## Features

- **Automatic Build Cancellation**: When enabled, automatically cancels the build when the first project fails
- **Error List Integration**: Optionally shows the Error List window after stopping the build
- **Menu Toggle**: Quickly enable/disable from the Build menu
- **Persistent Settings**: Your preferences are saved between sessions

## Installation

### From VSIX File
1. Download the `.vsix` file from the [Releases](https://github.com/jakenuts/stoponfirstbuilderror/releases) page
2. Close all Visual Studio instances
3. Double-click the `.vsix` file to install

### From Visual Studio Marketplace
*(Coming soon)*

## Usage

1. Open a solution with multiple projects in Visual Studio 2026
2. Go to **Build** menu
3. Toggle **Stop On First Build Error** to enable/disable
4. Toggle **Show Error List on Build Error** to control Error List behavior

### Settings

You can also configure the extension via **Tools → Options → Stop On First Build Error**:
- **Enabled**: Turn the extension on/off
- **Show Error List**: Automatically show Error List when build is stopped

## Building from Source

### Prerequisites
- Visual Studio 2026 with the **Visual Studio extension development** workload installed

### Build Steps
1. Clone this repository
2. Open `StopOnFirstBuildError2026.csproj` in Visual Studio 2026
3. Build the solution (Release configuration recommended)
4. The `.vsix` file will be in `bin\Release\`

## Attribution

This extension is a port of the original **StopOnFirstBuildError** extension by [Einar Egilsson](https://github.com/einaregilsson).

- **Original Repository**: https://github.com/einaregilsson/StopOnFirstBuildError
- **Original Author**: Einar Egilsson
- **Contributors**: Einar Egilsson, Steven Thuriot

The core build cancellation logic and architecture are derived from the original work.

## License

This project is licensed under the **GNU General Public License v3.0** - see the [LICENSE](LICENSE) file for details.

This is the same license as the original StopOnFirstBuildError extension.

## Changelog

### 1.0.0
- Initial release for Visual Studio 2026
- Ported from the original StopOnFirstBuildError extension
- Updated for VS 2026 (version 18.x) compatibility

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Related Projects

- [StopOnFirstBuildError](https://github.com/einaregilsson/StopOnFirstBuildError) - The original extension for VS 2019/2022
