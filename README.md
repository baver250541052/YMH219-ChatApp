# YMH219-ChatApp

`TcpListener` ve `TcpClient` kullanan, aynı bilgisayarda veya yerel ağda birden çok istemcinin yazışabildiği istemci-sunucu sohbet uygulamasıdır. Tek uygulama örneği hem sunucuyu başlatabilir hem de istemci olarak bağlanabilir.

## Özellikler

- TCP sunucusu başlatma ve kullanıcı adıyla bağlanma
- Birden çok istemci için zaman damgalı mesaj yayını
- Bağlı istemcilerin kullanıcı adı ve adres listesi
- Mesaj gönderme, bağlantıyı kesme ve okunabilir bağlantı hata mesajları
- Ağ okuma/yazma işlemlerinde `async` / `await`; JSON satır protokolü

## Teknolojiler

- C# ve .NET 10 Windows Forms (`net10.0-windows`)
- `TcpListener`, `TcpClient`, `NetworkStream`, `System.Text.Json`
- Harici NuGet paketi yok

## Çalıştırma

Windows ve .NET 10 SDK gerekir. Visual Studio'da `ChatApp.csproj` dosyasını açıp çalıştırın veya proje klasöründe:

```powershell
dotnet run
```

Deneme için sunucuyu başlatın, host alanını `127.0.0.1` bırakıp kullanıcı adı girin ve `BAĞLAN` düğmesine basın. İkinci istemci için uygulamayı tekrar açıp aynı host/port ve farklı bir kullanıcı adı kullanın. Yerel ağda sunucu bilgisayarının IP adresini host alanına yazın ve güvenlik duvarında seçilen TCP portuna izin verin.

## Ekran Görüntüleri

Bu görüntüler projedeki `--capture-readme` seçeneğiyle üretildi: `dotnet run -- --capture-readme docs/screenshots`.

![Bağlantı ayarları](docs/screenshots/01-baglanti.png)

![Mesaj ve istemci listesi](docs/screenshots/02-sohbet.png)

İkinci görüntü yalnızca arayüzün nasıl göründüğünü anlatan örnek satırlar içerir; canlı bağlantı için yukarıdaki çalıştırma adımlarını uygulayın.

## Sınırlamalar

- Eğitim amaçlıdır; kullanıcı doğrulaması, TLS şifrelemesi veya kalıcı mesaj geçmişi yoktur.
- Yerel ağ dışındaki bağlantılar için yönlendirici/güvenlik duvarı yapılandırması gerekir.

## Öğrenci Bilgisi

- Ad Soyad: Baver Katar
- Öğrenci No: 250541052
