using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BitsOtoTrade.Infrastructure.Veri;

/// <summary>
/// Her bağlantı açılışında hesap kapsamını oturum ayarı (<c>app.hesap_kapsami</c>) olarak yazar. Havuzdan gelen
/// bağlantıda önceki kapsam kalmasın diye her açılışta yeniden yazılır. Değer parametreyle gönderilir.
/// </summary>
internal sealed class KapsamKesicisi(HesapKapsami kapsam) : DbConnectionInterceptor
{
    private const string Sql = "SELECT set_config('app.hesap_kapsami', @kapsam, false)";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var komut = Komut(connection);
        komut.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var komut = Komut(connection);
        await komut.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand Komut(DbConnection baglanti)
    {
        var komut = baglanti.CreateCommand();
        komut.CommandText = Sql;
        var p = komut.CreateParameter();
        p.ParameterName = "kapsam";
        p.Value = kapsam.AyarDegeri;
        komut.Parameters.Add(p);
        return komut;
    }
}
