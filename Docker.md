# Docker

The repository's `Dockerfile` builds the Web API image.

```shell
docker build -t decenea-api:latest .
```

Run it against a reachable PostgreSQL instance. Secrets are passed as environment variables, never baked into the image:

```shell
docker run -d --name decenea-api -p 8080:8080 \
  -e ConnectionStrings__DeceneaDbConnectionString="Host=host.docker.internal;Port=5432;Username=postgres;Password=<password>;Database=Decenea" \
  -e Auth__JWTSigningKey="<at least 32 characters>" \
  -e Auth__Pepper="<base64 string>" \
  -e Cors__AllowedOrigins__0="https://<web app origin>" \
  decenea-api:latest
```

```shell
docker stop decenea-api && docker rm decenea-api
```
