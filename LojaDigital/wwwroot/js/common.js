// Utilidades compartilhadas
window.App = (function ($) {
    var brl = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

    var statusMap = {
        Pending: { text: 'Pendente', css: 'text-bg-warning' },
        Paid: { text: 'Pago', css: 'text-bg-success' },
        Failed: { text: 'Falhou', css: 'text-bg-danger' }
    };

    function showAlert(type, message) {
        var $a = $('<div class="alert alert-dismissible fade show" role="alert"></div>')
            .addClass('alert-' + type)
            .text(message)
            .append('<button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Fechar"></button>');
        $('#alert-area').empty().append($a);
    }

    // Extrai mensagem amigável de um ProblemDetails / ValidationProblemDetails
    function errorMessage(xhr) {
        var p = xhr.responseJSON;
        if (p && p.errors) return Object.values(p.errors).flat().join(' ');
        if (p && (p.detail || p.title)) return p.detail || p.title;
        if (xhr.status === 0) return 'Sem conexão com o servidor. Verifique sua internet.';
        return 'Erro inesperado. Tente novamente.';
    }

    function badge(status) {
        var s = statusMap[status] || { text: status, css: 'text-bg-secondary' };
        return { text: s.text, css: s.css };
    }

    return { brl: brl, showAlert: showAlert, errorMessage: errorMessage, badge: badge };
})(jQuery);
