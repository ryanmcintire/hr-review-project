.PHONY: install dev test seed build api web

install:
	dotnet restore PerformanceReview.slnx
	cd web && npm install

dev:
	@trap 'kill 0' EXIT; dotnet run --project Api & (cd web && npm run dev)

api:
	dotnet run --project Api

web:
	cd web && npm run dev

test:
	dotnet test PerformanceReview.slnx

seed:
	dotnet run --project Api -- seed

build:
	dotnet build PerformanceReview.slnx
	cd web && npm run build
