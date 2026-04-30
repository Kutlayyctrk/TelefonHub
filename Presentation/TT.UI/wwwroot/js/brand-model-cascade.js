function initBrandModelCascade(brandSelectId, modelSelectId, selectedModelId) {
    var brandSelect = document.getElementById(brandSelectId);
    var modelSelect = document.getElementById(modelSelectId);
    if (!brandSelect || !modelSelect) return;

    function loadModels(brandId, preselectModelId) {
        modelSelect.innerHTML = '<option value="">Se\u00e7iniz</option>';
        if (!brandId) return;

        fetch('/DeviceModel/GetByBrand?brandId=' + brandId)
            .then(function (response) { return response.json(); })
            .then(function (models) {
                models.forEach(function (m) {
                    var option = document.createElement('option');
                    option.value = m.id;
                    option.textContent = m.name;
                    if (preselectModelId && m.id == preselectModelId) {
                        option.selected = true;
                    }
                    modelSelect.appendChild(option);
                });
                // If Select2 is active on the model select, destroy and re-init to pick up new options
                if (typeof $ !== 'undefined' && $.fn.select2) {
                    var $model = $(modelSelect);
                    if ($model.data('select2')) {
                        var s2opts = $model.data('select2').options.options;
                        $model.select2('destroy').select2(s2opts);
                    }
                }
            });
    }

    // Use jQuery change event if available (required for Select2 compatibility)
    if (typeof $ !== 'undefined') {
        $(brandSelect).on('change', function () {
            loadModels(this.value, null);
        });
    } else {
        brandSelect.addEventListener('change', function () {
            loadModels(this.value, null);
        });
    }

    // On page load, if brand is already selected (Edit pages), load its models
    if (brandSelect.value) {
        loadModels(brandSelect.value, selectedModelId || null);
    }
}
