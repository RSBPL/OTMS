"use strict";
(function () {
    var COLORS = ['#1d6fb8', '#f59e0b', '#28a745', '#dc3545', '#6f42c1', '#17a2b8', '#fd7e14', '#20c997', '#6c757d', '#e83e8c'];

    function byId(id) { return document.getElementById(id); }

    function render(chartType, year, hospital, monthsVisible) {
        var container = byId('container');
        if (!container || !window.Highcharts) return;
        var chart = Highcharts.charts && Highcharts.charts[Highcharts.docIndex - 1];
        if (chart) { try { chart.destroy(); } catch (e) { } }
        container.innerHTML = '';

        if (!window.__otmsDashData) return;
        var data = window.__otmsDashData;
        var title = 'Organ Transplant by ' + (hospital || '') + ' ' + year;

        function onClick(point) {
            if (window.dotNetHelper && point && point.category) {
                window.dotNetHelper.invokeMethodAsync('OnChartPoint', point.category, point.series ? point.series.name : '');
            }
        }

        if (chartType === 'Pie') {
            var pieData = data.map(function (s, i) {
                var total = (s.data || []).reduce(function (a, b) { return a + (parseInt(b) || 0); }, 0);
                return { name: s.name, y: total, color: COLORS[i % COLORS.length] };
            }).filter(function (p) { return p.y > 0; });
            Highcharts.chart('container', {
                chart: { type: 'pie', backgroundColor: null, height: 420 },
                title: { text: title },
                tooltip: { pointFormat: '<b>{point.y}</b>' },
                plotOptions: { pie: { allowPointSelect: true, cursor: 'pointer', dataLabels: { enabled: true, format: '<b>{point.name}</b>: {point.y}' }, showInLegend: true } },
                series: [{ name: 'Organ Transplant', data: pieData }],
                credits: { enabled: false }
            });
            return;
        }

        var series = data.map(function (s, i) {
            return {
                name: s.name,
                data: s.data,
                color: COLORS[i % COLORS.length],
                point: { events: { click: function () { onClick(this); } } }
            };
        });

        Highcharts.chart('container', {
            chart: { type: chartType.toLowerCase(), backgroundColor: null, height: 420, zoomType: 'xy' },
            title: { text: title },
            xAxis: {
                categories: monthsVisible && monthsVisible.length === 12
                    ? ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
                    : monthsVisible,
                crosshair: true
            },
            yAxis: { title: { text: 'Number of Organs' }, allowDecimals: false },
            legend: { layout: 'vertical', align: 'right', verticalAlign: 'middle' },
            tooltip: { shared: true },
            plotOptions: { series: { label: { connectorAllowed: true } } },
            series: series,
            credits: { enabled: false }
        });
    }

    window.renderOtmsChart = function (chartType, year, hospital, monthsVisible, dataJson) {
        try { window.__otmsDashData = typeof dataJson === 'string' ? JSON.parse(dataJson) : dataJson; } catch (e) { }
        if (!window.__otmsDashData) window.__otmsDashData = [];
        render(chartType, year, hospital, monthsVisible);
    };

    window.initOtmsDashboard = function () {
        var state = window.__otmsDashState || { type: 'Column', year: String(new Date().getFullYear()) };
        render(state.type, state.year, state.hospital, state.months);
    };
})();
