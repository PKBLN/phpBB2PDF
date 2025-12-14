# Contributing to PHPBB2PDF

Thank you for your interest in contributing! This document provides guidelines and instructions for contributing to the project.

## Quick Start

1. Fork the repository
2. Clone your fork: `git clone https://github.com/YOUR_USERNAME/phpbb2pdf.git`
3. Create a feature branch: `git checkout -b feature/your-feature-name`
4. Make your changes
5. Test thoroughly
6. Commit: `git commit -m "Add: brief description"`
7. Push: `git push origin feature/your-feature-name`
8. Create a Pull Request

## Development Setup

### Prerequisites
- Windows 10/11 x64
- .NET Framework 4.8 SDK
- Visual Studio 2019+ or VS Code with C# extension
- Git

### Building from Source

```bash
# Clone the repository
git clone https://github.com/YOUR_USERNAME/phpbb2pdf.git
cd phpbb2pdf

# Restore NuGet packages
dotnet restore

# Build
dotnet build -c Release

# Or use the provided build script
build.bat
```

### Project Structure

```
PHPBB2PDF/
├── .github/workflows/     # GitHub Actions
├── Localization/          # Translation strings
├── BBCodeProcessor.cs     # BBCode parsing
├── ForumConverter.cs      # Main conversion logic
├── MySQL2SQLite.cs        # MySQL to SQLite converter
├── Program.cs             # CLI entry point
├── PHPBB2PDF.csproj       # Project file
├── build.bat              # Build script
└── README.md              # Documentation
```

## Coding Guidelines

### Style
- Use 4 spaces for indentation
- PascalCase for public members, camelCase for private
- Meaningful variable names (except loop counters)
- Add XML documentation for public methods
- Keep methods focused and under 100 lines when possible

### Example
```csharp
/// <summary>
/// Processes BBCode and converts it to HTML
/// </summary>
/// <param name="post">Raw post text with BBCode</param>
/// <returns>HTML-formatted text</returns>
public string ProcessBBCommands(string post)
{
    // Implementation
}
```

## Testing

Before submitting a PR, test with:
- Small forum dumps (<100 posts)
- Large forum dumps (>10,000 posts)
- Forums with nested quotes
- Forums with images and BBCode
- Private messages enabled/disabled
- Different table prefixes

## Adding Translations

To add a new language:

1. Open `Localization/Strings.cs`
2. Add your language code to the dictionary:

```csharp
["fr"] = new Dictionary<string, string>
{
    ["AppTitle"] = "=== Convertisseur de Forum vers PDF/HTML ===",
    // ... add all strings
}
```

3. Test by selecting your language at startup

## Bug Reports

Good bug reports include:
- Clear description of the issue
- Steps to reproduce
- Expected vs actual behavior
- Forum size and structure (if relevant)
- Error messages and stack traces
- OS and .NET version

## Feature Requests

When requesting features:
- Check existing issues first
- Describe the use case
- Explain why it would be useful
- Consider implementation complexity

## Pull Request Process

1. **Update Documentation**: If you add features, update README.md
2. **Add Tests**: Describe how you tested
3. **Follow Style**: Match existing code style
4. **One Feature Per PR**: Keep PRs focused
5. **Describe Changes**: Clear PR description with:
   - What was changed
   - Why it was changed
   - How to test it

### PR Title Format
- `Add: New feature description`
- `Fix: Bug description`
- `Update: Component name - what changed`
- `Refactor: What was refactored`

## Common Contribution Areas

### Easy (Good First Issues)
- Add translations
- Improve error messages
- Add unit tests
- Fix typos in documentation
- Improve BBCode regex patterns

### Medium
- Add new BBCode tags support
- Improve PDF styling
- Add new export formats
- Optimize performance

### Advanced
- Linux/macOS support
- Direct database connection
- GUI application
- Advanced BBCode parser
- Attachment export

## Code Review

All PRs require:
- Clean code that follows guidelines
- No breaking changes (unless discussed)
- Passing build in GitHub Actions
- Reviewer approval

## License

By contributing, you agree that your contributions will be licensed under the MIT License.

## Questions?

- Open an issue with the `question` label
- Check existing issues and discussions
- Read the README.md thoroughly

## Recognition

Contributors will be:
- Listed in release notes
- Credited in README.md (for significant contributions)
- Thanked in the community

Thank you for making PHPBB2PDF better!
