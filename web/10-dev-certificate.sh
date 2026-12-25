#!/bin/sh
# Creates a self-signed development certificate once and keeps it in web/certs.
# The Unity app trusts exactly this certificate (SHA-256 pinning), so TLS checks stay on.
set -e
cd /etc/nginx/certs
if [ ! -f server.crt ] || [ ! -f server.key ]; then
  openssl req -x509 -newkey rsa:2048 -nodes -days 730 -subj "/CN=EduEscape VR Development" \
    -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" -keyout server.key -out server.crt 2>/dev/null
  echo "Created development certificate"
fi
