# .secrets

Bu klasöre yalnız `*.template.json` şablonları commit edilir. Gerçek değerler buraya yazılsa bile
`.gitignore` nedeniyle repoya girmez; yine de tercih edilen yol `dotnet user-secrets` ve uygulamanın
şifreli kimlik kasasıdır. API anahtarı, şifre ve bağlantı dizesi sohbete, log'a ya da task dosyasına yazılmaz.
