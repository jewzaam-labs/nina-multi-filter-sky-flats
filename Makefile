# `make check` is the gate (format check, document reachability, build, unit tests, coverage).
.DEFAULT_GOAL := check
PWSH ?= powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass
PYTHON ?= python
# Packages run by test-manifest never run their install scripts.
export npm_config_ignore_scripts := true

.PHONY: help check sync-description test-description restore build-release build-package build-manifest install uninstall publish-manifest test-format test-reachability test-unit test-coverage test-manifest version-check format clean

help: ## Show available targets
	@grep -hE '^[a-zA-Z_-]+:.*## ' $(MAKEFILE_LIST) | sort | awk 'BEGIN {FS = ":.*## "}; {printf "%-20s %s\n", $$1, $$2}'

check: test-format test-reachability test-description version-check test-unit test-coverage ## Run the full quality gate (default)
	@echo check passed

test-format: ## Fail if code is not formatted
	dotnet format NinaMultiFilterSkyFlats.sln --verify-no-changes

test-reachability: ## Verify every document is reachable from README.md and CLAUDE.md
	$(PYTHON) scripts/reachability.py --check

test-unit: ## Build the plugin and run the unit tests
	$(PWSH) -File scripts/check.ps1

test-coverage: ## Fail if NinaMultiFilterSkyFlats.Core line coverage is below 90%
	$(PWSH) -File scripts/check.ps1 -Coverage

sync-description: ## Write docs/description.md into the plugin's LongDescription (AssemblyInfo.cs)
	$(PWSH) -File scripts/sync-description.ps1

test-description: ## Fail if the plugin's LongDescription differs from docs/description.md
	$(PWSH) -File scripts/sync-description.ps1 -Check

version-check: ## Validate the AssemblyInfo version (and that it is bumped vs origin/$BASE_REF when set)
	$(PWSH) -File scripts/version-check.ps1

test-manifest: ## Validate manifest.json against the vendored NINA manifest schema
	npx --yes -p ajv-cli@5.0.0 -p ajv-formats@2.1.1 ajv validate -s scripts/manifest.schema.json -d manifest.json -c ajv-formats --strict=false

restore: ## Restore packages (RESTORE_FLAGS=--locked-mode in CI)
	dotnet restore NinaMultiFilterSkyFlats.sln $(RESTORE_FLAGS)

build-release: restore ## Build the plugin in Release
	dotnet build src/NinaMultiFilterSkyFlats -c Release --nologo -v q --no-restore

build-package: build-release ## Zip the ship list and LICENSE as NinaMultiFilterSkyFlats.<version>.zip
	$(PWSH) -File scripts/build-package.ps1

build-manifest: build-package ## Write manifest.json for the zip (INSTALLER_URL or GITHUB_REPOSITORY sets the URL)
	$(PWSH) -File scripts/build-manifest.ps1

install: build-release ## Copy the plugin to NINA's plugin folder (NINA must be closed)
	$(PWSH) -File scripts/install.ps1

uninstall: ## Remove the plugin from NINA's plugin folder
	$(PWSH) -File scripts/uninstall.ps1

publish-manifest: ## Push the released manifest to your fork and print the PR title, body and link (needs your gh auth)
	$(PWSH) -File scripts/publish-manifest.ps1

format: ## Apply formatting
	dotnet format NinaMultiFilterSkyFlats.sln

clean: ## Remove build output
	dotnet clean NinaMultiFilterSkyFlats.sln