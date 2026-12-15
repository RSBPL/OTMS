"use strict";
(function () {
    function byId(id) { return document.getElementById(id); }

    function getUrl() {
        return "/api/dashboard/";
    }

    function httpGet(url, params) {
        return $.ajax({
            url: $.trim(url),
            type: "GET",
            data: params,
            dataType: "json"
        });
    }

    function ensureYears() {
        var ddl = byId("ddlYear");
        if (!ddl || ddl.options.length > 0) return;
        var year = new Date().getFullYear();
        for (var i = 0; i < 6; i++) {
            var y = year - i;
            var opt = document.createElement("option");
            opt.value = y;
            opt.text = y;
            ddl.appendChild(opt);
        }
    }

    function closeMsgBox() { }

    function MessageBox(msg) { console.error(msg); }

    function Area(jsonData, chartType) { CommonCharts(jsonData, chartType); }
    function Line(jsonData, chartType) { CommonCharts(jsonData, chartType); }
    function Column(jsonData, chartType) { CommonCharts(jsonData, chartType); }

    function Pie(jsonData, chartType) {
        Highcharts.chart('container', {
            chart: { plotBackgroundColor: null, plotBorderWidth: null, plotShadow: false, type: chartType.toLowerCase(), zoomType: 'xy' },
            title: { text: 'Organ Transplant by - ' + $("#ddlYear").val() },
            tooltip: { formatter: function () { return '<b>' + this.point.name + '</b>: ' + this.point.y; } },
            plotOptions: {
                pie: {
                    allowPointSelect: true, cursor: 'pointer',
                    dataLabels: { enabled: true, format: '<b>{point.name}</b>: {point.y}', style: { color: (Highcharts.theme && Highcharts.theme.contrastTextColor) || 'black' } },
                    showInLegend: true
                }
            },
            series: [{ name: 'Organ Transplant', data: jsonData }],
            credits: { enabled: false }
        }, function (chart) {
            if (!chart.series[0] || chart.series[0].data.length === 0) {
                chart.renderer.text('No Data Available', Math.max(40, chart.chartWidth / 2.6), 200)
                    .css({ color: '#dddddd', fontSize: '30px' }).add();
            }
        });
    }

    function CommonCharts(jsonData, chartType) {
        var hiddenField = (byId('hospitalNameHiddenField') || {}).value || '';
        Highcharts.chart('container', {
            chart: { type: chartType.toLowerCase() },
            title: { text: 'Organ Transplant by  ' + hiddenField + ' ' + $("#ddlYear").val() },
            yAxis: { title: { text: 'Number of Organs' } },
            legend: { layout: 'vertical', align: 'right', verticalAlign: 'middle' },
            plotOptions: {
                series: {
                    label: { connectorAllowed: true },
                    cursor: 'pointer',
                    point: {
                        events: {
                            click: function () { ShowPatientDetails(this.category, this.y); }
                        }
                    }
                }
            },
            xAxis: { categories: ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'] },
            series: jsonData,
            responsive: { rules: [{ condition: { maxWidth: 500 }, chartOptions: { legend: { layout: 'horizontal', align: 'center', verticalAlign: 'bottom' } } }] },
            credits: { enabled: false }
        }, function (chart) {
            if (!chart.series || chart.series.length === 0) {
                chart.renderer.text('No Data Available', Math.max(40, chart.chartWidth / 2.6), 200)
                    .css({ color: '#dddddd', fontSize: '30px' }).add();
            }
        });
    }

    function showModal() {
        var el = document.getElementById('modelPatientDetails');
        if (!el) return;
        if (window.bootstrap && bootstrap.Modal) {
            bootstrap.Modal.getOrCreateInstance(el).show();
        } else if (window.jQuery && $(el).modal) {
            $(el).modal('show');
        } else {
            el.style.display = 'block';
            el.classList.add('show');
        }
    }

    function ShowPatientDetails(category, value) {
        $("#modalHeader").html('');
        $("#tblBody").html('');
        var month = (category || '').toString().substring(0, 3);
        var parametersOjb = {
            year: $("#ddlYear").val(),
            month: month,
            bodyPart: $("#ddlBodyPart").val() || 'All'
        };
        var promise = httpGet(getUrl() + "summary", parametersOjb);
        promise.done(function (jsonString) {
            var data = typeof jsonString === 'string' ? JSON.parse(jsonString) : jsonString;
            $.each(data, function (index, value) {
                index++;
                $("#tblBody").append("<tr><td>" + index + "</td><td>" + (value.CaseId || '') + "</td><td>" + (value.Uhid || '') + "</td><td>" + (value.Name || '') + "</td><td>" + (value.Gender || '') + "</td><td>" + (value.DateOfBirth || '') + "</td><td>" + (value.BodyPart || '') + "</td><td>" + (value.RegistrationDate || '') + "</td><td>" + (value.TransplantDate || '') + "</td><td>" + (value.ConsultantName || '') + "</td><td>" + (value.PhysicianName || '') + "</td></tr>");
            });
        }).fail(function (xhr) {
            console.error(xhr.statusText);
        });
        $("#modalHeader").html('' + parametersOjb.month + '- ' + parametersOjb.year);
        showModal();
    }

    window.ShowPatientDetails = ShowPatientDetails;

    window.initOtmsDashboard = function () {
        ensureYears();

        $("i[id^='chart']").off('click.otms').on('click.otms', function () {
            closeMsgBox();
            $("#container").html("");
            var chartType = $(this).attr('id').replace('chart', '');
            var params = { type: chartType, year: $("#ddlYear").val(), month: $("#ddlMonth").val() };
            var promise = httpGet(getUrl() + "chart", params);
            promise.done(function (data) {
                var payload = typeof data === 'string' ? JSON.parse(data) : data;
                var drawChart = window[chartType] || (chartType === 'Area' ? Area : chartType === 'Line' ? Line : chartType === 'Pie' ? Pie : Column);
                if (typeof drawChart === 'function') { drawChart(payload, chartType); }
            }).fail(function (xhr) { console.error(xhr.statusText); });
        });

        $("#ddlYear,#ddlMonth").off('change.otms').on('change.otms', function () {
            var active = $("i[id^='chart']").first();
            $("#chartColumn").trigger("click");
        });

        if (!window.__otmsExcelBound) {
            window.__otmsExcelBound = true;
            $(document).on('click', '#export-excel', function (e) {
                window.open('data:application/vnd.ms-excel,' + encodeURIComponent($('#divTableData').html()));
                e.preventDefault();
            });
        }

        $("#chartColumn").trigger("click");
    };
})();