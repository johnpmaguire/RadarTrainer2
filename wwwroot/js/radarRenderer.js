// Drawing only: what is visible is decided by RadarSimulationEngine.
import { createChartPainter } from './chartPainter.js';

export function createRadar(canvas, chart) {
    const context = canvas.getContext('2d');
    const echoLayer = document.createElement('canvas');
    // The chart only changes when the picture does, so it is not redrawn for every sweep frame.
    const chartLayer = document.createElement('canvas');
    const paintChart = createChartPainter(chart);
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    let picture = null;
    let sweep = 0;
    let lastTime = 0;
    let frame = 0;

    const resizeObserver = new ResizeObserver(() => {
        const ratio = window.devicePixelRatio || 1;
        canvas.width = echoLayer.width = chartLayer.width = Math.round(canvas.clientWidth * ratio);
        canvas.height = echoLayer.height = chartLayer.height = Math.round(canvas.clientHeight * ratio);
        drawChart();
        drawEchoes();
        draw();
    });
    resizeObserver.observe(canvas);

    function view() {
        const ringRadius = Math.min(canvas.width, canvas.height) * 0.46;
        const scale = ringRadius / picture.rangeNm;
        return {
            ringRadius,
            scale,
            centreX: canvas.width / 2,
            centreY: canvas.height / 2,
            ratio: canvas.width / (canvas.clientWidth || 1)
        };
    }

    function drawChart() {
        if (!picture || chartLayer.width === 0) return;
        const { scale, centreX, centreY, ratio } = view();
        paintChart(chartLayer.getContext('2d'), centreX - picture.x * scale, centreY - picture.y * scale, scale, ratio);
    }

    function drawEchoes() {
        const layer = echoLayer.getContext('2d');
        layer.clearRect(0, 0, echoLayer.width, echoLayer.height);
        if (!picture) return;

        const { scale, centreX, centreY, ratio } = view();
        const echoes = picture.echoes;
        // A blue fringe under a red core, as on many chartplotter overlays.
        const passes = [
            { colour: '#2b2fb8', size: 1.35, minimum: 0 },
            { colour: '#d81f26', size: 0.9, minimum: 0.6 }
        ];
        for (const pass of passes) {
            layer.fillStyle = pass.colour;
            for (let i = 0; i < echoes.length; i += 4) {
                const intensity = echoes[i + 2];
                if (intensity < pass.minimum) continue;
                const x = centreX + (echoes[i] - picture.x) * scale;
                const y = centreY + (echoes[i + 1] - picture.y) * scale;
                const radius = Math.max(1.4 * ratio, echoes[i + 3] * scale * pass.size);
                layer.globalAlpha = 0.55 + intensity * 0.45;
                layer.beginPath();
                layer.arc(x, y, radius, 0, Math.PI * 2);
                layer.fill();
            }
        }
    }

    function draw() {
        context.fillStyle = '#b9c4c6';
        context.fillRect(0, 0, canvas.width, canvas.height);
        if (!picture || canvas.width === 0) return;

        const { ringRadius, scale, centreX, centreY, ratio } = view();
        const night = document.documentElement.dataset.theme === 'night';
        context.drawImage(chartLayer, 0, 0);
        if (night) {
            context.fillStyle = 'rgb(2 10 20 / 55%)';
            context.fillRect(0, 0, canvas.width, canvas.height);
        }

        if (picture.transmitting) {
            context.save();
            context.beginPath();
            context.arc(centreX, centreY, ringRadius, 0, Math.PI * 2);
            context.clip();
            context.globalAlpha = 0.88;
            context.drawImage(echoLayer, 0, 0);
            context.restore();
            if (picture.running && !reducedMotion) drawSweep(centreX, centreY, ringRadius);
        }

        drawRings(centreX, centreY, scale, ratio, night);
        if (picture.target) drawTrack(picture.target, centreX, centreY, scale, ratio, night);
        drawVessel(centreX, centreY, ratio);
        drawNorthArrow(ratio, night);
    }

    function drawSweep(x, y, radius) {
        const end = sweep - Math.PI / 2;
        const gradient = context.createConicGradient(end - Math.PI / 3, x, y);
        gradient.addColorStop(0, 'rgb(40 255 140 / 0%)');
        gradient.addColorStop(1 / 6, 'rgb(40 255 140 / 28%)');
        gradient.addColorStop(1 / 6 + 0.001, 'rgb(40 255 140 / 0%)');
        context.fillStyle = gradient;
        context.beginPath();
        context.moveTo(x, y);
        context.arc(x, y, radius, end - Math.PI / 3, end);
        context.fill();
    }

    function drawRings(x, y, scale, ratio, night) {
        context.strokeStyle = night ? '#e4edf4' : '#17202a';
        context.fillStyle = context.strokeStyle;
        context.font = `600 ${12 * ratio}px system-ui, sans-serif`;
        context.textAlign = 'center';
        const count = Math.round(picture.rangeNm / picture.ringSpacingNm);
        for (let ring = 1; ring <= count; ring++) {
            const distance = ring * picture.ringSpacingNm;
            context.lineWidth = (ring === count ? 2 : 1) * ratio;
            context.beginPath();
            context.arc(x, y, distance * scale, 0, Math.PI * 2);
            context.stroke();
            context.fillText(`${Number(distance.toFixed(2))} NM`, x, y + distance * scale - 5 * ratio);
        }
    }

    // A circle on the tracked target with a line showing where it will be in six minutes.
    function drawTrack(target, centreX, centreY, scale, ratio, night) {
        const x = centreX + (target.x - picture.x) * scale;
        const y = centreY + (target.y - picture.y) * scale;
        const course = target.courseDegrees * Math.PI / 180;
        const length = target.speedKnots / 10 * scale;
        const radius = 11 * ratio;
        context.strokeStyle = night ? '#7dffb0' : '#004d26';
        context.lineWidth = 2.5 * ratio;
        context.beginPath();
        context.arc(x, y, radius, 0, Math.PI * 2);
        context.moveTo(x + Math.sin(course) * radius, y - Math.cos(course) * radius);
        context.lineTo(x + Math.sin(course) * Math.max(radius, length), y - Math.cos(course) * Math.max(radius, length));
        context.stroke();
    }

    function drawVessel(x, y, ratio) {
        context.save();
        context.translate(x, y);
        context.rotate(picture.heading * Math.PI / 180);

        context.strokeStyle = '#111';
        context.lineWidth = 1.5 * ratio;
        context.beginPath();
        context.moveTo(0, 0);
        context.lineTo(0, -Math.hypot(canvas.width, canvas.height));
        context.stroke();

        context.scale(ratio, ratio);
        context.fillStyle = '#fff';
        context.lineWidth = 2;
        context.beginPath();
        context.moveTo(0, -13);
        context.lineTo(8, 10);
        context.lineTo(0, 6);
        context.lineTo(-8, 10);
        context.closePath();
        context.fill();
        context.stroke();
        context.restore();
    }

    function drawNorthArrow(ratio, night) {
        context.save();
        context.translate(canvas.width - 28 * ratio, 30 * ratio);
        context.scale(ratio, ratio);
        context.fillStyle = night ? '#e4edf4' : '#17202a';
        context.beginPath();
        context.moveTo(0, -18);
        context.lineTo(7, 2);
        context.lineTo(-7, 2);
        context.fill();
        context.font = '700 14px system-ui, sans-serif';
        context.textAlign = 'center';
        context.fillText('N', 0, 17);
        context.restore();
    }

    function animate(time) {
        const elapsed = Math.min(100, time - lastTime);
        lastTime = time;
        if (picture?.running && picture.transmitting && !reducedMotion) {
            sweep = (sweep + elapsed / 2500 * Math.PI * 2) % (Math.PI * 2);
            draw();
        }
        frame = requestAnimationFrame(animate);
    }
    frame = requestAnimationFrame(animate);

    const themeObserver = new MutationObserver(() => draw());
    themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });

    return {
        update(next) {
            picture = next;
            drawChart();
            drawEchoes();
            draw();
        },
        dispose() {
            cancelAnimationFrame(frame);
            resizeObserver.disconnect();
            themeObserver.disconnect();
        }
    };
}
