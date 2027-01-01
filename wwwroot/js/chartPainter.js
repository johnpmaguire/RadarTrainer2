// Draws the fictional chart in a familiar paper-chart style.
const colours = {
    deep: '#f4f8f8',
    middle: '#d3ecf6',
    shallow: '#a9daf0',
    drying: '#a8c89a',
    land: '#f1d98c',
    coast: '#5d5a45',
    ink: '#33414d',
    seaInk: '#5b7184',
    magenta: '#a23b82'
};

function toPath(shapes, closed) {
    const path = new Path2D();
    for (const points of shapes) {
        points.forEach(([x, y], index) => index === 0 ? path.moveTo(x, y) : path.lineTo(x, y));
        if (closed) path.closePath();
    }
    return path;
}

export function createChartPainter(chart) {
    const land = toPath(chart.land, true);
    const shoals = toPath(chart.shoals, true);
    const structures = toPath(chart.structures, false);

    return (context, originX, originY, scale, ratio) => {
        const { width, height } = context.canvas;
        const toScreen = (x, y) => [originX + x * scale, originY + y * scale];
        const isVisible = (x, y) => x > -80 && y > -40 && x < width + 80 && y < height + 40;

        context.setTransform(1, 0, 0, 1, 0, 0);
        context.fillStyle = colours.deep;
        context.fillRect(0, 0, width, height);

        // Shapes are stored in nautical miles, so scale the canvas rather than every point.
        context.setTransform(scale, 0, 0, scale, originX, originY);
        context.lineJoin = 'round';
        context.lineCap = 'round';
        for (const [distance, colour] of [[0.9, colours.middle], [0.4, colours.shallow]]) {
            context.strokeStyle = colour;
            context.lineWidth = distance;
            context.stroke(land);
        }
        context.fillStyle = colours.shallow;
        context.fill(shoals);
        context.strokeStyle = colours.seaInk;
        context.lineWidth = ratio / scale;
        context.setLineDash([4 * ratio / scale, 3 * ratio / scale]);
        context.stroke(shoals);
        context.setLineDash([]);

        context.strokeStyle = colours.drying;
        context.lineWidth = 0.09;
        context.stroke(land);
        context.fillStyle = colours.land;
        context.fill(land);
        context.strokeStyle = colours.coast;
        context.lineWidth = 1.2 * ratio / scale;
        context.stroke(land);
        context.lineWidth = Math.max(0.025, 3 * ratio / scale);
        context.stroke(structures);
        context.setTransform(1, 0, 0, 1, 0, 0);

        drawSoundings(context, toScreen, isVisible, scale, ratio);
        drawLabels(context, toScreen, isVisible, scale, ratio);
        for (const mark of chart.marks) {
            const [x, y] = toScreen(mark.x, mark.y);
            if (isVisible(x, y)) drawMark(context, mark, x, y, scale, ratio);
        }
    };

    function drawSoundings(context, toScreen, isVisible, scale, ratio) {
        // Thin the grid at longer ranges so that depths never crowd each other.
        const every = Math.max(1, Math.ceil(55 * ratio / (0.4 * scale)));
        context.fillStyle = colours.seaInk;
        context.font = `italic ${11 * ratio}px Georgia, serif`;
        context.textAlign = 'center';
        for (const [soundingX, soundingY, depth, column, row] of chart.soundings) {
            if (column % every || row % every) continue;
            const [x, y] = toScreen(soundingX, soundingY);
            if (isVisible(x, y)) context.fillText(depth, x, y);
        }
    }

    function drawLabels(context, toScreen, isVisible, scale, ratio) {
        context.textAlign = 'center';
        for (const label of chart.labels) {
            const [x, y] = toScreen(label.x, label.y);
            if (!isVisible(x, y)) continue;
            const sea = label.kind === 'sea';
            context.fillStyle = sea ? colours.seaInk : colours.ink;
            context.font = `${sea ? 'italic 500' : '700'} ${13 * ratio}px Georgia, serif`;
            context.fillText(label.text, x, y);
        }
    }

    function drawMark(context, mark, x, y, scale, ratio) {
        context.save();
        context.translate(x, y);
        context.scale(ratio, ratio);
        context.strokeStyle = '#1c232b';
        context.lineWidth = 1;

        const shape = (colour, points) => {
            context.beginPath();
            points.forEach(([px, py], index) => index === 0 ? context.moveTo(px, py) : context.lineTo(px, py));
            context.closePath();
            context.fillStyle = colour;
            context.fill();
            context.stroke();
        };
        const disc = (colour, radius, offsetY) => {
            context.beginPath();
            context.arc(0, offsetY, radius, 0, Math.PI * 2);
            context.fillStyle = colour;
            context.fill();
            context.stroke();
        };

        switch (mark.type) {
            case 'port':
                shape('#d5302f', [[-4, 0], [-4, -11], [4, -11], [4, 0]]);
                break;
            case 'starboard':
                shape('#1f8f4e', [[-5, 0], [0, -12], [5, 0]]);
                break;
            case 'safeWater':
                disc('#d5302f', 6, -7);
                shape('#ffffff', [[-2, -1], [-2, -13], [2, -13], [2, -1]]);
                break;
            case 'cardinalSouth':
                shape('#f2c500', [[-4, 0], [-4, -6], [4, -6], [4, 0]]);
                shape('#1c232b', [[-4, -6], [-4, -12], [4, -12], [4, -6]]);
                shape('#1c232b', [[-4, -20], [4, -20], [0, -15]]);
                break;
            case 'lighthouse':
                shape(colours.magenta, [[0, 0], [16, -7], [14, -12]]);
                disc('#1c232b', 3, 0);
                break;
            default:
                disc('#f2c500', 3, 0);
        }

        // Buoy names only appear once there is room for them.
        if (mark.label && (mark.type === 'lighthouse' || scale / ratio > 140)) {
            context.fillStyle = colours.ink;
            context.font = '11px system-ui, sans-serif';
            context.textAlign = 'left';
            context.fillText(mark.label, 9, 11);
        }
        context.restore();
    }
}
