// Hizmet ciro raporu: REST API'yi jQuery ile çağırır, gelen JSON'u tabloya yazar.
$(function () {
    function raporuGetir() {
        $("#hata").addClass("d-none");

        // $.getJSON: GET isteği atar, cevabı JSON olarak alır.
        // İkinci parametredeki değerler adrese ?baslangic=...&bitis=... olarak eklenir.
        $.getJSON("/api/raporlar/hizmetciro", {
            baslangic: $("#baslangic").val(),
            bitis: $("#bitis").val()
        })
            .done(function (satirlar) {
                var tbody = $("#raporSatirlari").empty();
                var toplamSayi = 0;
                var toplamCiro = 0;

                if (satirlar.length === 0) {
                    tbody.append("<tr><td colspan='4' class='text-muted'>Bu aralıkta tamamlanan randevu yok.</td></tr>");
                }

                $.each(satirlar, function (i, s) {
                    // .text() kullanıldı: hizmet adındaki olası HTML etiketleri çalışmaz, yazı olarak görünür
                    var tr = $("<tr>");
                    tr.append($("<td>").text(s.hizmetAdi));
                    tr.append($("<td>").text(s.klinikAdi));
                    tr.append($("<td class='text-end'>").text(s.randevuSayisi));
                    tr.append($("<td class='text-end'>").text(s.toplamCiro.toFixed(2)));
                    tbody.append(tr);

                    toplamSayi += s.randevuSayisi;
                    toplamCiro += s.toplamCiro;
                });

                $("#toplamSayi").text(toplamSayi);
                $("#toplamCiro").text(toplamCiro.toFixed(2));
            })
            .fail(function (xhr) {
                // 400 gelirse sunucunun mesajı gösterilir
                var mesaj = xhr.status === 400 ? xhr.responseText : "Rapor alınamadı (durum kodu: " + xhr.status + ").";
                $("#hata").text(mesaj).removeClass("d-none");
            });
    }

    $("#raporGetir").on("click", raporuGetir);
    raporuGetir(); // sayfa açılınca tüm zamanların raporu gelsin
});
