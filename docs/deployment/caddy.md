# Caddy reverse-proxy deployment

This setup runs the React/Vite frontend, the ASP.NET Core API, and Caddy with Docker Compose. Caddy is the only service published to the host: it serves the frontend over HTTPS using its local private CA and forwards `/api/*` requests to the API over the Compose network.

## Request flow

```text
Browser -- HTTPS (Caddy local CA) --> Caddy gateway
										 |-- /api/* --> API container (HTTP :8080)
										 `-- everything else --> built React app
```

TLS ends at Caddy. The API is deliberately not published on a host port; its HTTP connection from Caddy stays on the Compose network. This is appropriate for local or controlled private-network use, not a substitute for a reviewed production security, secrets, and network policy.

## Prerequisites and start-up

Install Docker Desktop (or Docker Engine with the Compose plugin). From the repository root:

```powershell
Copy-Item .env.example .env
docker compose config
docker compose up --build -d
```

The default binding is loopback-only, so open <https://labinventory.localhost>. The browser will initially report that it does not trust Caddy's certificate until the local root certificate is installed as described below. HTTP on `http://labinventory.localhost` redirects to HTTPS. The API's current sample endpoint is available at `https://labinventory.localhost/api/WeatherForecast` after trust is configured.

To stop the stack without deleting the CA or its certificates:

```powershell
docker compose down
```

Do not use `docker compose down -v` unless you intend to delete Caddy's persisted CA and certificate state. Removing the `caddy_data` volume creates a different local CA; all clients will have to trust the new root.

## Trust the private CA

Caddy creates a local root CA and stores it in the persistent `caddy_data` volume. After starting the stack and allowing Caddy to initialize, export only the public root certificate:

```powershell
docker compose cp gateway:/data/caddy/pki/authorities/local/root.crt ./caddy-root.crt
```

The root certificate is public, but distributing it establishes trust in certificates issued by this CA. Verify its origin/fingerprint through a trusted channel before installing it on shared or managed devices. Never export, publish, or commit `root.key`, which is the CA's private signing key and remains inside the protected Docker volume.

On Windows, install for the current user from an elevated or regular PowerShell session as appropriate for your organization's policy:

```powershell
Import-Certificate -FilePath .\caddy-root.crt -CertStoreLocation Cert:\CurrentUser\Root
```

On macOS, import `caddy-root.crt` into the login or System keychain using Keychain Access and mark the root certificate trusted according to your organization's policy. On Debian/Ubuntu, install it in the system trust store:

```sh
sudo cp caddy-root.crt /usr/local/share/ca-certificates/labinventory-caddy.crt
sudo update-ca-certificates
```

Restart the browser or client after importing the root. Some browsers (including Firefox, depending on configuration) use a separate certificate store. Remove the root certificate from client trust stores when this deployment is retired. The certificate file exported to the repository root is ignored by Git; still keep the CA private key and Docker volume protected and backed up according to local policy.

## Configuration

Compose reads an optional `.env` file next to `compose.yaml`. Start from `.env.example`, then change only what your environment needs:

| Variable | Default | Purpose |
| --- | --- | --- |
| `APP_DOMAIN` | `labinventory.localhost` | Hostname used by Caddy for the site and certificate. |
| `BIND_ADDRESS` | `127.0.0.1` | Host interface to publish. Keep loopback for one-machine use; set to an appropriate LAN interface or `0.0.0.0` only when remote clients should connect and network policy allows it. |
| `HTTP_PORT` | `80` | Caddy's HTTP listener and published host port. HTTP redirects to HTTPS. |
| `HTTPS_PORT` | `443` | Caddy's HTTPS listener and published host port. Caddy also publishes this port over UDP for HTTP/3. |

When changing either port, the Compose mapping and Caddy listener are changed together, so Caddy's redirects use the configured HTTPS port. For example, set `HTTP_PORT=8080` and `HTTPS_PORT=8443`, then browse to `https://labinventory.localhost:8443`.

`.localhost` resolves to the local machine and is intended for same-machine development. For other devices, use a hostname in a domain you control, configure DNS (or a managed hosts-file entry) to point it at the host running Compose, set `APP_DOMAIN`, and install the generated CA root on every client. Ensure firewalls permit the selected ports. Do not rely on an arbitrary hostname resolving across your LAN.

## Routing and frontend API calls

The Caddyfile at `CETYS_LabInventory/Caddyfile` is mounted read-only into the gateway. It uses `tls internal` to request certificates from Caddy's local CA. `/api` and `/api/*` are matched before the frontend handler; Caddy removes the `/api` prefix and proxies the request to `api:8080`. This prefix removal keeps the current API route `/WeatherForecast` reachable as `/api/WeatherForecast` at the browser. Use same-origin paths such as `/api/WeatherForecast` from frontend code rather than hard-coding a container name or API port.

All other paths are served from the built frontend. `try_files {path} /index.html` supports client-side routes by falling back to the SPA entry point. Add or adjust API routes and frontend paths together if the API is later standardized to include an `/api` route prefix; in that case, remove or revise `uri strip_prefix /api` so the prefix is not removed twice.

The frontend image is built from `CETYS_LabInventory/CETYS.LabInventory.Front/Dockerfile`; it runs `npm ci` and `npm run build`, then copies the static build into the Caddy image. The API uses its existing Dockerfile. Rebuild after frontend, API, or Dockerfile changes with `docker compose up --build -d`.

## Customize Caddy or add services

Edit `CETYS_LabInventory/Caddyfile`, then validate and reload it without rebuilding the image:

```powershell
docker compose exec gateway caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
docker compose exec gateway caddy reload --config /etc/caddy/Caddyfile --adapter caddyfile
```

The Compose network provides service-name DNS, so `api:8080` is the API upstream. Add additional Caddy matchers/handlers for new routes, and keep application containers off host-published ports unless direct access is explicitly needed. For a different frontend server, replace the `root`/`file_server` handler with `reverse_proxy <service>:<port>` and add that service to Compose.

`ReverseProxy__HandlesHttps=true` is set only for the Compose API. It tells the API not to issue its own HTTPS redirect: TLS is terminated at Caddy and the proxy-to-API hop is HTTP. If deploying the API directly without an HTTPS-terminating proxy, leave this setting unset/false so the API's normal HTTPS-redirection middleware remains active. Keep API port 8080 private behind the proxy.

Caddy forwards request metadata such as the original scheme and client address, but the current API does not process forwarded headers. If future authentication, callback URLs, redirects, or IP-based rules need that information, add ASP.NET Core forwarded-header middleware and trust only the Caddy proxy/network; do not clear trusted-proxy checks when the API can be reached by untrusted clients.

## Troubleshooting

- **Port already allocated:** change `HTTP_PORT` and `HTTPS_PORT` in `.env`, then run `docker compose up -d` again. Use the resulting HTTPS port in the URL.
- **Certificate warning persists:** confirm the exported root came from this running stack, the client imported it into a trusted root store, and the browser was restarted. For Firefox, check its certificate-store settings.
- **Caddy cannot issue or retain certificates:** check `docker compose logs gateway` and verify the `caddy_data` volume is present and writable.
- **Frontend loads but API returns 502:** check `docker compose logs api gateway`; confirm the API is listening on port 8080 and the Compose services share their default network.
- **Unexpected API 404:** use the public `/api/...` prefix. Caddy strips that prefix before forwarding to the API.
- **Caddyfile changes are not active:** run the validation and reload commands above, or restart the gateway with `docker compose restart gateway`.
