// Randevu formunda yalnız seçilen hizmeti veren veterinerleri gösterir.
$(function () {
    function veterinerleriSuz() {
        var hizmetId = $("#HizmetId").val();

        $("#VeterinerId option[data-hizmetler]").each(function () {
            var hizmetler = $(this).attr("data-hizmetler").split(",");
            var uygun = hizmetler.includes(hizmetId);
            $(this).prop("hidden", !uygun).prop("disabled", !uygun);

            // Gizlenen veteriner seçili kalmasın
            if (!uygun && $(this).prop("selected")) {
                $("#VeterinerId").val("");
            }
        });
    }

    $("#HizmetId").on("change", veterinerleriSuz);
    veterinerleriSuz();
});
