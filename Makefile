# `make check` is the gate (format check, document reachability, build, unit tests, coverage).
.DEFAULT_GOAL := check
PWSH ?= powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass
PYTHON ?= python

.PHONY: help check test-format test-reachability test-unit test-coverage format clean

help: ## Show available targets
	@grep -hE '^[a-zA-Z_-]+:.*## ' $(MAKEFILE_LIST) | sort | awk 'BEGIN {FS = ":.*## "}; {printf "%-20s %s\n", $$1, $$2}'

check: test-format test-reachability test-unit test-coverage ## Run the full quality gate (default)
	@echo check passed

test-format: ## Fail if code is not formatted
	dotnet format SkyFlat.sln --verify-no-changes

test-reachability: ## Verify every document is reachable from README.md and CLAUDE.md
	$(PYTHON) scripts/reachability.py --check

test-unit: ## Build the plugin and run the unit tests
	$(PWSH) -File scripts/check.ps1

test-coverage: ## Fail if SkyFlat.Core line coverage is below 90%
	$(PWSH) -File scripts/check.ps1 -Coverage

format: ## Apply formatting
	dotnet format SkyFlat.sln

clean: ## Remove build output
	dotnet clean SkyFlat.sln