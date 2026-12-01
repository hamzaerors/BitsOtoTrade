# BitsOtoTrade kapsayıcıları (PRJ-0004 T17). Bağlam: repo kökü.
#   docker compose -f ops/docker/compose.yaml --env-file ops/docker/.env up -d --build
# Aşamalar: derle (SDK) → api, worker, goc (migration paketi), web (nginx + Blazor WASM).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derle
# Sürümdeki commit kısaltması (.git bağlama girmez): KAYNAK_SURUMU=$(git rev-parse --short HEAD)
ARG KAYNAK_SURUMU=""
WORKDIR /kaynak
COPY . .
# İsteğe bağlı: TLS denetleyen kurumsal proxy arkasında derleme için ek CA (BuildKit secret, imaja girmez):
#   docker build --secret id=ek_ca,src=kurum-ca.crt ...   Proxy için Docker'ın HTTPS_PROXY derleme argümanı kullanılır.
RUN --mount=type=secret,id=ek_ca,required=false \
    if [ -f /run/secrets/ek_ca ]; then cp /run/secrets/ek_ca /usr/local/share/ca-certificates/ek-ca.crt && update-ca-certificates >/dev/null; fi \
 && dotnet tool restore \
 && dotnet publish src/BitsOtoTrade.Api -c Release -o /yayin/api -p:SourceRevisionId="$KAYNAK_SURUMU" \
 && dotnet publish src/BitsOtoTrade.Worker -c Release -o /yayin/worker -p:SourceRevisionId="$KAYNAK_SURUMU" \
 && dotnet publish src/BitsOtoTrade.Web -c Release -o /yayin/web -p:SourceRevisionId="$KAYNAK_SURUMU" \
 && dotnet ef migrations bundle -p src/BitsOtoTrade.Infrastructure --configuration Release -o /yayin/goc/efbundle --self-contained -r linux-x64

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /uygulama
COPY --from=derle /yayin/api .
# Kalıcı klasörler uygulama kullanıcısına ait (adlandırılmış birim ilk açılışta bu sahipliği alır).
RUN mkdir -p /veri/anahtarlar /veri/loglar && chown -R app:app /veri
USER app
ENV ASPNETCORE_URLS=http://+:8080 Gunluk__Klasor=/veri/loglar Guvenlik__AnahtarKlasoru=/veri/anahtarlar
EXPOSE 8080
ENTRYPOINT ["dotnet", "BitsOtoTrade.Api.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS worker
WORKDIR /uygulama
COPY --from=derle /yayin/worker .
RUN mkdir -p /veri/loglar && chown -R app:app /veri
USER app
ENV Gunluk__Klasor=/veri/loglar
ENTRYPOINT ["dotnet", "BitsOtoTrade.Worker.dll"]

# Migration'ları sahip kullanıcısıyla bir kez uygular ve çıkar (bağlantı ortam değişkeninden).
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS goc
WORKDIR /goc
COPY --from=derle /yayin/goc/efbundle .
USER app
ENTRYPOINT ["sh", "-c", "exec ./efbundle --connection \"$GOC_BAGLANTISI\""]

FROM nginx:1.27-alpine AS web
COPY ops/docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=derle /yayin/web/wwwroot /usr/share/nginx/html
EXPOSE 8080
