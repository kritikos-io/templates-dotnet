#Requires -Version 7.4

[CmdletBinding()]
param(
  [string] $RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path,
  [switch] $SelfTest
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$RepositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$modulePath = Join-Path $RepositoryRoot 'artifacts/agent-tools/powershell-yaml/0.4.12/powershell-yaml.psd1'
if (Test-Path -LiteralPath $modulePath) {
  Import-Module $modulePath
} else {
  Import-Module -FullyQualifiedName @{ ModuleName = 'powershell-yaml'; RequiredVersion = '0.4.12' }
}

function Get-MarkdownLinkIssues {
  param([string] $Content, [string] $FilePath)

  $document = (ConvertFrom-Markdown -InputObject $Content).Tokens
  foreach ($node in [Markdig.Syntax.MarkdownObjectExtensions]::Descendants($document)) {
    if ($node -isnot [Markdig.Syntax.Inlines.LinkInline]) {
      continue
    }
    $target = $node.Url
    if ([string]::IsNullOrWhiteSpace($target) -or $target -match '^[a-zA-Z][a-zA-Z0-9+.-]*:|^#|^//') {
      continue
    }
    $target = [Uri]::UnescapeDataString(($target -split '[?#]', 2)[0])
    $basePath = [IO.Path]::GetDirectoryName($FilePath)
    if ($target.StartsWith('/')) {
      $basePath = $RepositoryRoot
      $target = $target.TrimStart('/')
    }
    $resolved = [IO.Path]::GetFullPath((Join-Path $basePath $target))
    $relative = [IO.Path]::GetRelativePath($RepositoryRoot, $resolved)
    if ($relative -eq '..' -or $relative -match '^\.\.[/\\]' -or [IO.Path]::IsPathRooted($relative)) {
      "Local link escapes repository: $($node.Url)"
    } elseif (-not (Test-Path -LiteralPath $resolved)) {
      "Missing local link target: $($node.Url)"
    }
  }
}

function Get-SkillIssues {
  param([string] $Content, [string] $FilePath)

  $frontmatter = [regex]::Match($Content, '\A---\r?\n(?<yaml>.*?)\r?\n---(?:\r?\n|\z)', 'Singleline')
  if (-not $frontmatter.Success) {
    'Missing or unterminated YAML frontmatter.'
    return
  }
  try {
    $metadata = ConvertFrom-Yaml -Yaml $frontmatter.Groups['yaml'].Value
    if ($metadata -isnot [System.Collections.IDictionary]) {
      'YAML frontmatter must be a mapping.'
      return
    }
  } catch {
    "Invalid YAML frontmatter: $($_.Exception.Message)"
    return
  }
  $name = $metadata['name']
  $directoryName = [IO.Path]::GetFileName([IO.Path]::GetDirectoryName($FilePath))
  if ($name -isnot [string] -or $name.Length -gt 64 -or $name -cnotmatch '^[a-z0-9]+(-[a-z0-9]+)*$' -or $name -cne $directoryName) {
    'Skill name must match its directory and contain 1-64 lowercase letters, digits or single separating hyphens.'
  }
  $description = $metadata['description']
  if ($description -isnot [string] -or [string]::IsNullOrWhiteSpace($description) -or $description.Length -gt 1024) {
    'Skill description must be a nonempty string of at most 1024 characters.'
  }
  foreach ($field in 'user-invocable', 'disable-model-invocation') {
    if ($metadata.Contains($field) -and $metadata[$field] -isnot [bool]) {
      "Frontmatter '$field' must be a YAML boolean."
    }
  }
  $body = $Content.Substring($frontmatter.Length)
  if ([string]::IsNullOrWhiteSpace($body)) {
    'Skill body must not be empty.'
  }
  if (($Content -split '\r?\n').Count -gt 500) {
    'SKILL.md exceeds the repository budget of 500 lines; move detail into linked references.'
  }
  Get-MarkdownLinkIssues -Content $body -FilePath $FilePath
}

if ($SelfTest) {
  $fixturePath = Join-Path $RepositoryRoot '.github/skills/fixture/SKILL.md'
  $valid = "---`nname: fixture`ndescription: 'Validate fixture skills. Use when: testing.'`n---`n# Fixture`n"
  $cases = @(
    @{ Name = 'valid'; Content = $valid; Expected = '' }
    @{ Name = 'multiline description'; Content = $valid.Replace("'Validate fixture skills. Use when: testing.'", "|`n  Validate fixtures.`n  Use when testing."); Expected = '' }
    @{ Name = 'missing frontmatter'; Content = '# Fixture'; Expected = 'frontmatter' }
    @{ Name = 'invalid YAML'; Content = $valid.Replace('name: fixture', 'name: [fixture'); Expected = 'Invalid YAML' }
    @{ Name = 'duplicate keys'; Content = $valid.Replace('name: fixture', "name: fixture`nname: other"); Expected = 'Invalid YAML' }
    @{ Name = 'name mismatch'; Content = $valid.Replace('name: fixture', 'name: other'); Expected = 'Skill name' }
    @{ Name = 'invalid name'; Content = $valid.Replace('name: fixture', 'name: Bad--Name'); Expected = 'Skill name' }
    @{ Name = 'empty description'; Content = $valid.Replace("'Validate fixture skills. Use when: testing.'", "''"); Expected = 'description' }
    @{ Name = 'long description'; Content = $valid.Replace("'Validate fixture skills. Use when: testing.'", ('x' * 1025)); Expected = 'description' }
    @{ Name = 'boolean type'; Content = $valid.Replace('name: fixture', "name: fixture`nuser-invocable: 'false'"); Expected = 'YAML boolean' }
    @{ Name = 'empty body'; Content = "---`nname: fixture`ndescription: Fixture`n---`n"; Expected = 'body' }
    @{ Name = 'line budget'; Content = $valid + ("line`n" * 501); Expected = '500 lines' }
    @{ Name = 'missing link'; Content = $valid + '[missing](./absent.md)'; Expected = 'Missing local link' }
    @{ Name = 'reference link'; Content = $valid + "[missing][resource]`n`n[resource]: ./absent.md"; Expected = 'Missing local link' }
    @{ Name = 'missing image'; Content = $valid + '![missing](./absent.png)'; Expected = 'Missing local link' }
    @{ Name = 'outside link'; Content = $valid + '[outside](../../../../outside.md)'; Expected = 'escapes repository' }
    @{ Name = 'existing link'; Content = $valid + '[readme](../../../README.md#features)'; Expected = '' }
    @{ Name = 'external link'; Content = $valid + '[source](https://example.com/absent.md)'; Expected = '' }
    @{ Name = 'code example'; Content = $valid + '`[example](./absent.md)`'; Expected = '' }
  )
  foreach ($case in $cases) {
    $issues = @(Get-SkillIssues -Content $case.Content -FilePath $fixturePath)
    if (($case.Expected -eq '' -and $issues.Count -ne 0) -or ($case.Expected -ne '' -and -not ($issues -match [regex]::Escape($case.Expected)))) {
      throw "Self-test '$($case.Name)' failed: $($issues -join '; ')"
    }
  }
  Write-Output "Passed $($cases.Count) validator self-tests."
}

$skillsRoot = Join-Path $RepositoryRoot '.github/skills'
$directories = @(Get-ChildItem -LiteralPath $skillsRoot -Directory)
if ($directories.Count -eq 0) {
  throw 'No skill directories found.'
}
$failures = [System.Collections.Generic.List[string]]::new()
foreach ($directory in $directories) {
  $skillPath = Join-Path $directory.FullName 'SKILL.md'
  if (-not (Test-Path -LiteralPath $skillPath -PathType Leaf)) {
    $failures.Add("$($directory.Name): missing SKILL.md")
    continue
  }
  foreach ($issue in @(Get-SkillIssues -Content (Get-Content -LiteralPath $skillPath -Raw) -FilePath $skillPath)) {
    $failures.Add("$($directory.Name): $issue")
  }
}
foreach ($file in Get-ChildItem -LiteralPath $skillsRoot -Filter '*.md' -File -Recurse | Where-Object Name -ne 'SKILL.md') {
  foreach ($issue in @(Get-MarkdownLinkIssues -Content (Get-Content -LiteralPath $file.FullName -Raw) -FilePath $file.FullName)) {
    $failures.Add("$($file.FullName): $issue")
  }
}
if ($failures.Count -gt 0) {
  throw "Skill validation failed:`n$($failures -join "`n")"
}
Write-Output "Validated $($directories.Count) skills and local Markdown resource links."
