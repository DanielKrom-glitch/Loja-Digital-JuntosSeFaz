$(function () {
    $.getJSON('/api/products')
        .done(function (items) {
            var $list = $('#products').empty();

            items.forEach(function (p) {
                var $col = $(
                    '<div class="col-12 col-md-6 col-lg-4">' +
                    '<div class="card h-100 shadow-sm"><div class="card-body d-flex flex-column">' +
                    '<h5 class="card-title"></h5>' +
                    '<p class="card-text text-muted flex-grow-1"></p>' +
                    '<div class="d-flex justify-content-between align-items-center">' +
                    '<strong class="fs-5"></strong>' +
                    '<a class="btn btn-primary">Comprar</a>' +
                    '</div></div></div></div>');

                // .text() evita XSS
                $col.find('.card-title').text(p.name);
                $col.find('.card-text').text(p.description);
                $col.find('strong').text(App.brl.format(p.price));
                $col.find('a').attr('href', '/Checkout?productId=' + encodeURIComponent(p.id));
                $list.append($col);
            });

            if (!items.length) $list.append('<div class="col-12 text-muted">Nenhum produto disponível.</div>');
        })
        .fail(function (xhr) {
            $('#products').empty();
            App.showAlert('danger', App.errorMessage(xhr));
        });
});
