# The solution lives one directory below the repository root.
set working-directory := "CETYS_LabInventory"

# Show available commands when just is run without a recipe.
default: help

help:
	@just --list

# Restore dependencies for the complete solution.
restore:
	dotnet restore "CETYS.LabInventory.slnx"

# Build all solution projects. Override configuration with: just build Release
build configuration="Debug": restore
	dotnet build "CETYS.LabInventory.slnx" --configuration "{{configuration}}" --no-restore

# Run the solution's test projects. Override configuration with: just test Release
test configuration="Debug": restore
	dotnet test "CETYS.LabInventory.slnx" --configuration "{{configuration}}" --no-restore

# Start the API using its local HTTP launch profile.
run-api:
	dotnet run --project "LabInventory.API/CETYS.LabInventory.API.csproj" --launch-profile http

# Start the background worker in a separate terminal.
run-worker:
	dotnet run --project "CETYS.LabInventory.Worker/CETYS.LabInventory.Worker.csproj"

# Remove generated build outputs for all solution projects.
clean:
	dotnet clean "CETYS.LabInventory.slnx"
