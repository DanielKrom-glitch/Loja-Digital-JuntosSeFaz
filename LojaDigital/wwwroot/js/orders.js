$(function () {
    $.getJSON('/api/payments')
        .done(function (items) {
            var $body = $('#orders-table tbody').empty();

            if (!items.length) {
                $body.append('<tr><td colspan="4" class="text-muted">Você ainda não fez nenhum pedido.</td></tr>');
                return;
            }

            items.forEach(function (p) {
                var b = App.badge(p.status);
                var $tr = $('<tr><td></td><td></td><td></td><td><span class="badge"></span></td></tr>');
                $tr.find('td:eq(0)').text(new Date(p.createdAt + 'Z').toLocaleString('pt-BR'));
                $tr.find('td:eq(1)').text(p.productName);
                $tr.find('td:eq(2)').text(App.brl.format(p.amount));
                $tr.find('.badge').addClass(b.css).text(b.text);
                $body.append($tr);
            });
        })
        .fail(function (xhr) {
            $('#orders-table tbody').empty();
            if (xhr.status === 401) {
                window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent('/Orders');
                return;
            }
            App.showAlert('danger', App.errorMessage(xhr));
        });
});
