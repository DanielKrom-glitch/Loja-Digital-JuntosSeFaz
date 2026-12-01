$(function () {
    // Só segue para endereços locais (o servidor já valida, aqui é uma segunda checagem).
    var returnUrl = String($('#auth').data('return-url') || '/');
    if (returnUrl.charAt(0) !== '/' || returnUrl.charAt(1) === '/') returnUrl = '/';

    function send(url, payload, $btn, label) {
        $btn.prop('disabled', true).text('Aguarde...');

        $.ajax({
            url: url,
            method: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(payload)
        })
            .done(function () { window.location.href = returnUrl; })
            .fail(function (xhr) {
                App.showAlert('danger', App.errorMessage(xhr));
                $btn.prop('disabled', false).text(label);
            });
    }

    var emailRegex = /^\S+@\S+\.\S+$/;

    $('#login-form').on('submit', function (e) {
        e.preventDefault();

        var email = $('#email').val().trim();
        var password = $('#password').val();

        if (!emailRegex.test(email)) return App.showAlert('warning', 'Informe um e-mail válido.');
        if (!password) return App.showAlert('warning', 'Informe a senha.');

        send('/api/auth/login', { email: email, password: password }, $('#btn-login'), 'Entrar');
    });

    $('#register-form').on('submit', function (e) {
        e.preventDefault();

        var name = $('#name').val().trim();
        var email = $('#email').val().trim();
        var password = $('#password').val();

        if (name.length < 3) return App.showAlert('warning', 'Informe seu nome completo.');
        if (!emailRegex.test(email)) return App.showAlert('warning', 'Informe um e-mail válido.');
        if (password.length < 8) return App.showAlert('warning', 'A senha deve ter pelo menos 8 caracteres.');
        if (password !== $('#confirm').val()) return App.showAlert('warning', 'As senhas não conferem.');

        send('/api/auth/register', { name: name, email: email, password: password }, $('#btn-register'), 'Criar conta');
    });
});
