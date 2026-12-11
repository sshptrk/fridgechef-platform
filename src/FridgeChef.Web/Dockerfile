# Stage 1: Prepare static assets
FROM alpine:3.20 AS build
WORKDIR /build
COPY index.html .

# Stage 2: Unprivileged Nginx Runtime (non-root user UID 101)
FROM nginxinc/nginx-unprivileged:1.27-alpine AS final
USER root
# hadolint ignore=DL3018
RUN apk update && apk upgrade --no-cache
USER nginx
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build --chown=101:101 /build/index.html /usr/share/nginx/html/index.html

EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=5s --retries=3 \
  CMD wget --no-verbose --tries=1 --spider http://127.0.0.1:8080/ || exit 1