FROM nginx:1.28-alpine
RUN apk add --no-cache openssl
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY 10-dev-certificate.sh /docker-entrypoint.d/10-dev-certificate.sh
RUN sed -i 's/\r$//' /docker-entrypoint.d/10-dev-certificate.sh && chmod +x /docker-entrypoint.d/10-dev-certificate.sh
EXPOSE 8443 8081
