$(function () {
    var $root = $('#checkout');
    var productId = parseInt($root.data('product-id'), 10);
    var allowSim = $root.data('allow-sim') === true;
    var pollTimer = null;
    var paymentId = null;

    // Chave de idempotência: identifica UMA tentativa de compra.
    // Reenvios dessa mesma tentativa (duplo clique, retry de rede) usam a mesma chave,
    // então o servidor devolve o mesmo pagamento em vez de criar outra cobrança.
    function newKey() {
        if (window.crypto && crypto.randomUUID) return crypto.randomUUID();
        return 'k-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 12);
    }
    var idempotencyKey = newKey();

    // Carrega o produto
    $.getJSON('/api/products/' + productId)
        .done(function (p) {
            $('#product-name').text(p.name);
            $('#product-desc').text(p.description);
            $('#product-price').text(App.brl.format(p.price));
        })
        .fail(function (xhr) {
            $('#product-name').text('Produto indisponível');
            $('#btn-pay').prop('disabled', true);
            App.showAlert('danger', xhr.status === 404 ? 'Produto não encontrado.' : App.errorMessage(xhr));
        });

    $('#checkout-form').on('submit', function (e) {
        e.preventDefault();

        var payload = {
            productId: productId,
            customerName: $('#customerName').val().trim(),
            customerEmail: $('#customerEmail').val().trim()
        };

        // validação rápida no cliente (a API valida de novo)
        if (payload.customerName.length < 3) return App.showAlert('warning', 'Informe seu nome completo.');
        if (!/^\S+@\S+\.\S+$/.test(payload.customerEmail)) return App.showAlert('warning', 'Informe um e-mail válido.');

        var $btn = $('#btn-pay').prop('disabled', true).text('Gerando Pix...');

        $.ajax({
            url: '/api/payments',
            method: 'POST',
            contentType: 'application/json',
            headers: { 'Idempotency-Key': idempotencyKey },
            data: JSON.stringify(payload)
        })
            .done(function (pay) {
                paymentId = pay.id;
                $('#alert-area').empty();
                $('#checkout-form').addClass('d-none');
                $('#pix-code').val(pay.pixCode || '');
                $('#link-orders').attr('href', '/Orders?email=' + encodeURIComponent(pay.customerEmail));
                if (allowSim) $('#btn-simulate').removeClass('d-none');
                $('#payment-panel').removeClass('d-none');
                renderStatus(pay.status);
                startPolling();
            })
            .fail(function (xhr) {
                // Se o servidor respondeu com erro, essa tentativa terminou: a próxima é uma nova tentativa.
                // Se não houve resposta (status 0, falha de rede), mantém a chave: o pedido pode ter sido criado.
                if (xhr.status >= 400) idempotencyKey = newKey();

                App.showAlert('danger', App.errorMessage(xhr));
                $btn.prop('disabled', false).text('Gerar Pix');
            });
    });

    $('#btn-copy').on('click', function () {
        var code = $('#pix-code').val();
        if (navigator.clipboard) {
            navigator.clipboard.writeText(code).then(function () { App.showAlert('success', 'Código copiado!'); });
        } else {
            $('#pix-code').trigger('select');
            document.execCommand('copy');
            App.showAlert('success', 'Código copiado!');
        }
    });

    $('#btn-simulate').on('click', function () {
        var $b = $(this).prop('disabled', true);
        $.post('/api/payments/' + paymentId + '/simulate-approval')
            .done(function (pay) { renderStatus(pay.status); })
            .fail(function (xhr) { App.showAlert('danger', App.errorMessage(xhr)); })
            .always(function () { $b.prop('disabled', false); });
    });

    function renderStatus(status) {
        var b = App.badge(status);
        $('#status-badge').attr('class', 'badge ' + b.css).text(b.text);

        if (status !== 'Pending') {
            stopPolling();
            $('#btn-simulate').addClass('d-none');
            if (status === 'Paid') App.showAlert('success', 'Pagamento confirmado! Obrigado pela compra.');
            if (status === 'Failed') App.showAlert('danger', 'O pagamento não foi concluído. Tente novamente.');
        }
    }

    function startPolling() {
        stopPolling();
        pollTimer = setInterval(function () {
            $.getJSON('/api/payments/' + paymentId)
                .done(function (pay) {
                    // Caso a resposta de criação tenha vindo sem o código (reenvio durante a criação), preenche agora.
                    if (pay.pixCode && !$('#pix-code').val()) $('#pix-code').val(pay.pixCode);
                    renderStatus(pay.status);
                });
            // erros de rede no polling são ignorados; a próxima tentativa corrige
        }, 4000);
    }

    function stopPolling() {
        if (pollTimer) { clearInterval(pollTimer); pollTimer = null; }
    }
});
