# `make check` is the gate. On Windows without make, run `powershell -File scripts/check.ps1` (same build and tests).
.DEFAULT_GOAL := check
PWSH ?= powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass

.PHONY: help check test-format test-unit format clean

help: ## List targets
	@grep -E '^[a-zA-Z_-]+:.*##' $(MAKEFILE_LIST) | sed 's/:.*##/\t/'

check: test-format test-unit ## Check formatting, build the plugin and run the unit tests (read-only gate)
	@echo check passed

test-format: ## Fail if code is not formatted
	dotnet format SkyFlat.sln --verify-no-changes

test-unit: ## Build the plugin and run the unit tests
	$(PWSH) -File scripts/check.ps1

format: ## Apply formatting
	dotnet format SkyFlat.sln

clean: ## Remove build output
	dotnet clean SkyFlat.sln