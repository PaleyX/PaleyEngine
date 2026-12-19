# PaleyEngine Docker Commands

Run these commands from PowerShell in the PaleyEngine solution directory.

## 1. Original Docker Deployment

Uses the original database mounted read-only from the Windows filesystem.

**Start:**

`docker compose -f docker-compose.yml up -d`

**Stop and remove containers:**

`docker compose -f docker-compose.yml down`

**Browser:** http://localhost:8081

## 2. Azure Test Deployment

Uses the self-contained API image with the original 53-million-record database embedded.

No Windows database mount is required.

**Start:**

`docker compose -f docker-compose.azure.yml up -d`

**Stop and remove containers:**

`docker compose -f docker-compose.azure.yml down`

**Browser:** http://localhost:8083

## 3. Rebuild the Azure API Image

Run from the solution directory:

`.\Build-AzureApi.ps1 -DatabasePath "C:\Users\jonat\source\repos\FreshCount - Original\DBNEW"`

This creates or updates:

`paleyengine-api-azure:local`

Restart the Azure test deployment after rebuilding to ensure it uses the updated image.

## 4. Useful Docker Commands

**List running containers:**

`docker ps`

**Monitor memory and CPU usage:**

`docker stats`

**Monitor only the Azure API:**

`docker stats paleyengine-azure-test-api-1`

**List Docker images:**

`docker image ls`

**View Azure test logs:**

`docker compose -f docker-compose.azure.yml logs`

## Notes

- The `-d` option runs containers in the background.
- Closing PowerShell does not stop detached containers.
- `docker compose down` stops and removes the deployment's containers and network.
- Docker images are preserved and can be reused.
- Both deployments can run simultaneously because they use different browser ports.
- Neither deployment requires an Azure subscription.