// Veteriner formunda yalnız seçilen kliniğin hizmetlerini gösterir.
$(function () {
    function hizmetleriSuz() {
        var klinikId = $("#KlinikId").val();
        var gorunen = 0;

        $(".hizmet-satiri").each(function () {
            var uygun = String($(this).data("klinik")) === klinikId;
            $(this).toggle(uygun);

            if (uygun) {
                gorunen++;
            } else {
                // Gizlenen hizmet işaretli kalıp sunucuya gitmesin
                $(this).find("input").prop("checked", false);
            }
        });

        $("#hizmetUyari").toggle(gorunen === 0);
    }

    $("#KlinikId").on("change", hizmetleriSuz);
    hizmetleriSuz();
});
