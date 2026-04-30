function initRepairCustomer() {
    var toggle = document.getElementById('customerToggle');
    var existingSection = document.getElementById('existingCustomerSection');
    var newSection = document.getElementById('newCustomerSection');
    var customerSelect = document.getElementById('CustomerId');
    var repairForm = document.getElementById('repairCreateForm');

    if (!toggle || !existingSection || !newSection || !customerSelect || !repairForm) return;

    toggle.addEventListener('change', function () {
        if (this.checked) {
            existingSection.style.display = 'none';
            newSection.style.display = '';
            customerSelect.removeAttribute('required');
            customerSelect.value = '';
        } else {
            existingSection.style.display = '';
            newSection.style.display = 'none';
            customerSelect.setAttribute('required', 'required');
        }
    });

    repairForm.addEventListener('submit', function (e) {
        if (!toggle.checked) return;

        e.preventDefault();

        var fullName = document.getElementById('NewCustomerName').value.trim();
        var phone = document.getElementById('NewCustomerPhone').value.trim();
        var email = document.getElementById('NewCustomerEmail').value.trim();

        if (!fullName || !phone) {
            alert('M\u00fc\u015fteri ad\u0131 ve telefon numaras\u0131 zorunludur.');
            return;
        }

        var token = repairForm.querySelector('input[name="__RequestVerificationToken"]').value;

        fetch('/Customer/CreateQuick', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token
            },
            body: JSON.stringify({ fullName: fullName, phoneNumber: phone, email: email || null })
        })
        .then(function (response) {
            if (!response.ok) throw new Error('M\u00fc\u015fteri olu\u015fturulamad\u0131.');
            return response.json();
        })
        .then(function (data) {
            var option = document.createElement('option');
            option.value = data.id;
            option.textContent = data.fullName;
            option.selected = true;
            customerSelect.appendChild(option);

            toggle.checked = false;
            existingSection.style.display = '';
            newSection.style.display = 'none';

            repairForm.submit();
        })
        .catch(function (err) {
            alert(err.message || 'Bir hata olu\u015ftu.');
        });
    });
}
