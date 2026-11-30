$(function () {
    function load(email) {
        $.getJSON('/api/payments', { email: email })
            .done(function (items) {
                var $body = $('#orders-table tbody').empty();

                if (!items.length) {
                    $body.append('<tr><td colspan="4" class="text-muted">Nenhum pedido encontrado.</td></tr>');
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
            .fail(function (xhr) { App.showAlert('danger', App.errorMessage(xhr)); });
    }

    $('#orders-form').on('submit', function (e) {
        e.preventDefault();
        var email = $('#email').val().trim();
        if (!/^\S+@\S+\.\S+$/.test(email)) return App.showAlert('warning', 'Informe um e-mail válido.');
        load(email);
    });

    var preset = new URLSearchParams(window.location.search).get('email');
    if (preset) {
        $('#email').val(preset);
        load(preset);
    }
});
