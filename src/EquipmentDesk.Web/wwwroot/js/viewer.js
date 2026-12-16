/* Equipment desk: a small 3D viewer, written without a library.
 *
 * Each picture is a model built from two kinds of part, boxes and cylinders,
 * and drawn with WebGL: flat grey faces with ink edges, like a line drawing
 * you can turn. Drag it, or use the arrow keys.
 *
 *   geometry   Mesh, box() and cyl(): turn parts into triangles and edge lines
 *   models     one function per picture, keyed by the same words the app stores
 *   viewer     the WebGL part: shaders, camera, drawing, mouse, touch and keys
 *   page       finds every <canvas data-shape="…"> and starts a viewer on it,
 *              and paints a small still picture into every <canvas data-thumb="…">
 *
 * Everything above the "viewer" marker is plain arithmetic. It also runs under
 * Node, which is how the models are tested.
 */
(function (root) {
    'use strict';

    /* ---------------------------------------------------------------- geometry */

    // Greys only. In this app colour is kept for the status of an item.
    const TONES = {
        plate: [0.97, 0.98, 0.98],
        light: [0.86, 0.89, 0.91],
        mid: [0.66, 0.71, 0.75],
        dark: [0.30, 0.34, 0.39],
        ink: [0.09, 0.11, 0.14],
        screen: [0.16, 0.21, 0.26],
    };

    function rad(degrees) { return degrees * Math.PI / 180; }
    function sub(a, b) { return [a[0] - b[0], a[1] - b[1], a[2] - b[2]]; }
    function cross(a, b) { return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]; }
    function normalize(v) {
        const length = Math.hypot(v[0], v[1], v[2]) || 1;
        return [v[0] / length, v[1] / length, v[2] / length];
    }

    // Turns a point about the x axis, then y, then z. Angles are in degrees.
    function rotate(p, r) {
        let x = p[0], y = p[1], z = p[2];
        if (r[0]) { const c = Math.cos(rad(r[0])), s = Math.sin(rad(r[0])); const y2 = y * c - z * s; z = y * s + z * c; y = y2; }
        if (r[1]) { const c = Math.cos(rad(r[1])), s = Math.sin(rad(r[1])); const x2 = x * c + z * s; z = -x * s + z * c; x = x2; }
        if (r[2]) { const c = Math.cos(rad(r[2])), s = Math.sin(rad(r[2])); const x2 = x * c - y * s; y = x * s + y * c; x = x2; }
        return [x, y, z];
    }

    // Triangles for the faces and line segments for the edges.
    function Mesh() {
        this.positions = [];
        this.normals = [];
        this.colours = [];
        this.lines = [];
    }

    Mesh.prototype.vertex = function (p, n, colour) {
        this.positions.push(p[0], p[1], p[2]);
        this.normals.push(n[0], n[1], n[2]);
        this.colours.push(colour[0], colour[1], colour[2]);
    };

    // A flat face. The corners go anticlockwise when seen from outside.
    Mesh.prototype.face = function (corners, tone, outline) {
        const n = normalize(cross(sub(corners[1], corners[0]), sub(corners[2], corners[0])));
        const colour = TONES[tone];
        for (let i = 1; i < corners.length - 1; i++) {
            this.vertex(corners[0], n, colour);
            this.vertex(corners[i], n, colour);
            this.vertex(corners[i + 1], n, colour);
        }
        if (outline !== false) {
            for (let i = 0; i < corners.length; i++) {
                const a = corners[i], b = corners[(i + 1) % corners.length];
                this.lines.push(a[0], a[1], a[2], b[0], b[1], b[2]);
            }
        }
    };

    // Where a part goes: "shift" slides it before it is turned (so that it can
    // hinge on an edge instead of its middle), "rot" turns it, "at" moves it.
    function placer(options) {
        const at = options.at || [0, 0, 0], rot = options.rot || [0, 0, 0], shift = options.shift || [0, 0, 0];
        return function (p) {
            const q = rotate([p[0] + shift[0], p[1] + shift[1], p[2] + shift[2]], rot);
            return [q[0] + at[0], q[1] + at[1], q[2] + at[2]];
        };
    }

    // A box w wide (x), h tall (y) and d deep (z). Before it is turned and
    // moved it stands on the ground, centred on the origin.
    function box(mesh, w, h, d, options) {
        options = options || {};
        const tone = options.tone || 'plate', place = placer(options);
        const x = w / 2, z = d / 2;
        const v = [
            place([-x, 0, -z]), place([x, 0, -z]), place([x, 0, z]), place([-x, 0, z]),
            place([-x, h, -z]), place([x, h, -z]), place([x, h, z]), place([-x, h, z]),
        ];
        mesh.face([v[3], v[2], v[6], v[7]], tone);   // front
        mesh.face([v[1], v[0], v[4], v[5]], tone);   // back
        mesh.face([v[2], v[1], v[5], v[6]], tone);   // right
        mesh.face([v[0], v[3], v[7], v[4]], tone);   // left
        mesh.face([v[7], v[6], v[5], v[4]], tone);   // top
        mesh.face([v[0], v[1], v[2], v[3]], tone);   // bottom
    }

    // A cylinder of radius r and height h, standing on the ground on its end
    // before it is turned and moved. The side is shaded smoothly; the two rims
    // are its edges.
    function cyl(mesh, r, h, options) {
        options = options || {};
        const tone = options.tone || 'plate', sides = options.sides || 28;
        const place = placer(options), turn = function (p) { return rotate(p, options.rot || [0, 0, 0]); };
        const colour = TONES[tone], top = [], bottom = [];
        for (let i = 0; i < sides; i++) {
            const a0 = (i / sides) * 2 * Math.PI, a1 = ((i + 1) / sides) * 2 * Math.PI;
            const c0 = Math.cos(a0), s0 = Math.sin(a0), c1 = Math.cos(a1), s1 = Math.sin(a1);
            const b0 = place([r * c0, 0, r * s0]), b1 = place([r * c1, 0, r * s1]);
            const t0 = place([r * c0, h, r * s0]), t1 = place([r * c1, h, r * s1]);
            const n0 = turn([c0, 0, s0]), n1 = turn([c1, 0, s1]);
            mesh.vertex(b0, n0, colour); mesh.vertex(t0, n0, colour); mesh.vertex(t1, n1, colour);
            mesh.vertex(b0, n0, colour); mesh.vertex(t1, n1, colour); mesh.vertex(b1, n1, colour);
            mesh.lines.push(t0[0], t0[1], t0[2], t1[0], t1[1], t1[2], b0[0], b0[1], b0[2], b1[0], b1[1], b1[2]);
            top.push(t0);
            bottom.push(b0);
        }
        mesh.face(top.slice().reverse(), options.cap || tone, false);
        mesh.face(bottom, options.cap || tone, false);
    }

    // The smallest box that holds every point of a mesh.
    function bounds(mesh) {
        const min = [Infinity, Infinity, Infinity], max = [-Infinity, -Infinity, -Infinity];
        for (let i = 0; i < mesh.positions.length; i += 3) {
            for (let k = 0; k < 3; k++) {
                min[k] = Math.min(min[k], mesh.positions[i + k]);
                max[k] = Math.max(max[k], mesh.positions[i + k]);
            }
        }
        return { min: min, max: max };
    }

    // How far the farthest point of a mesh is from a given centre.
    function reach(mesh, centre) {
        let farthest = 0;
        for (let i = 0; i < mesh.positions.length; i += 3) {
            farthest = Math.max(farthest, Math.hypot(mesh.positions[i] - centre[0], mesh.positions[i + 1] - centre[1], mesh.positions[i + 2] - centre[2]));
        }
        return farthest;
    }

    /* ------------------------------------------------------------------ models
       Sizes are in arbitrary units; the viewer scales every model to fit. The
       ground is y = 0, x runs left to right, and the front of a thing faces +z. */

    const MODELS = {
        box: function (m) {
            box(m, 2.2, 1.5, 1.8, { tone: 'light' });
            box(m, 2.24, 0.02, 0.34, { at: [0, 1.5, 0], tone: 'mid' });           // tape along the top
            box(m, 0.34, 0.5, 0.02, { at: [0, 1.0, 0.9], tone: 'mid' });          // and down the front
            box(m, 0.34, 0.5, 0.02, { at: [0, 1.0, -0.92], tone: 'mid' });
        },

        projector: function (m) {
            box(m, 3.2, 0.9, 2.3, { at: [0, 0.12, 0], tone: 'plate' });
            cyl(m, 0.47, 0.34, { at: [0.85, 0.57, 1.15], rot: [90, 0, 0], tone: 'dark', cap: 'ink' });   // lens barrel
            cyl(m, 0.3, 0.05, { at: [0.85, 0.57, 1.49], rot: [90, 0, 0], tone: 'screen', cap: 'screen' });
            box(m, 1.1, 0.5, 0.03, { at: [-0.85, 0.32, 1.15], tone: 'dark' });    // vent beside the lens
            box(m, 0.9, 0.04, 0.5, { at: [-0.8, 1.02, -0.4], tone: 'light' });    // buttons on top
            box(m, 1.6, 0.4, 0.03, { at: [0.4, 0.36, -1.165], tone: 'dark' });    // sockets at the back
            cyl(m, 0.12, 0.12, { at: [-1.3, 0, 0.9], tone: 'dark' });             // three feet
            cyl(m, 0.12, 0.12, { at: [1.3, 0, 0.9], tone: 'dark' });
            cyl(m, 0.12, 0.12, { at: [0, 0, -0.9], tone: 'dark' });
        },

        speakerphone: function (m) {
            cyl(m, 1.5, 0.28, { tone: 'dark', sides: 40 });
            cyl(m, 1.28, 0.1, { at: [0, 0.28, 0], tone: 'mid', sides: 40 });       // the grille
            cyl(m, 0.42, 0.06, { at: [0, 0.38, 0], tone: 'plate' });               // the button in the middle
            box(m, 0.5, 0.03, 0.16, { at: [0, 0.38, 0.95], tone: 'light' });       // volume keys
            box(m, 0.16, 0.03, 0.16, { at: [-0.75, 0.38, 0.6], tone: 'light' });
            box(m, 0.16, 0.03, 0.16, { at: [0.75, 0.38, 0.6], tone: 'light' });
        },

        laptop: function (m) {
            box(m, 3.2, 0.14, 2.2, { tone: 'light' });                              // base
            box(m, 2.8, 0.015, 1.0, { at: [0, 0.14, -0.3], tone: 'dark' });         // keyboard
            box(m, 1.1, 0.015, 0.6, { at: [0, 0.14, 0.68], tone: 'mid' });          // trackpad
            box(m, 3.2, 2.05, 0.09, { at: [0, 0.14, -1.06], rot: [-14, 0, 0], tone: 'light' });   // lid, leaning back
            const lean = rotate([0, 0.12, 0.05], [-14, 0, 0]);
            box(m, 2.9, 1.78, 0.01, { at: [0, 0.14 + lean[1], -1.06 + lean[2]], rot: [-14, 0, 0], tone: 'screen' });
        },

        printer: function (m) {
            box(m, 1.9, 1.25, 2.1, { tone: 'plate' });
            box(m, 1.9, 0.3, 1.5, { at: [0, 1.25, -0.3], tone: 'light' });          // the lid over the roll
            box(m, 1.3, 0.1, 0.03, { at: [0, 0.82, 1.05], tone: 'ink' });           // the slot
            box(m, 1.1, 0.015, 0.75, { at: [0, 0.86, 1.05], rot: [12, 0, 0], tone: 'plate' });   // a label coming out
            box(m, 0.5, 0.03, 0.22, { at: [0.5, 1.25, 0.72], tone: 'mid' });        // buttons
            cyl(m, 0.07, 0.03, { at: [-0.55, 1.25, 0.72], tone: 'dark' });
        },

        whiteboard: function (m) {
            box(m, 3.6, 2.2, 0.08, { at: [0, 1.35, 0], tone: 'mid' });              // the board
            box(m, 3.36, 1.96, 0.01, { at: [0, 1.47, 0.045], tone: 'plate' });      // its writing face
            box(m, 2.6, 0.06, 0.22, { at: [0, 1.32, 0.14], tone: 'mid' });          // the pen tray
            for (const x of [-1.72, 1.72]) {
                box(m, 0.1, 3.6, 0.1, { at: [x, 0.16, 0], tone: 'mid' });             // a post
                box(m, 0.1, 0.1, 1.5, { at: [x, 0.16, 0], tone: 'mid' });             // its foot
                cyl(m, 0.12, 0.1, { at: [x - 0.05, 0.12, 0.62], rot: [0, 0, -90], tone: 'dark' });    // two wheels
                cyl(m, 0.12, 0.1, { at: [x - 0.05, 0.12, -0.62], rot: [0, 0, -90], tone: 'dark' });
            }
        },

        handtruck: function (m) {
            const lean = [-10, 0, 0];                                               // the frame leans back
            const up = function (height) { return rotate([0, height, 0], lean); };
            for (const x of [-0.62, 0.62]) {
                box(m, 0.1, 3.5, 0.1, { at: [x, 0.42, -0.1], rot: lean, tone: 'mid' });      // side rails
                cyl(m, 0.42, 0.2, { at: [x * 1.42 - (x > 0 ? 0 : 0.2), 0.42, -0.42], rot: [0, 0, -90], tone: 'dark', cap: 'mid' });   // wheels
            }
            for (const height of [0.9, 1.9, 2.9]) {
                const p = up(height);
                box(m, 1.24, 0.1, 0.08, { at: [0, 0.42 + p[1], -0.1 + p[2]], rot: lean, tone: 'mid' });   // cross bars
            }
            const top = up(3.5);
            box(m, 1.5, 0.12, 0.12, { at: [0, 0.42 + top[1], -0.1 + top[2]], rot: lean, tone: 'dark' });  // the handle
            box(m, 1.5, 0.06, 1.0, { at: [0, 0.02, 0.42], tone: 'light' });         // the toe plate
            cyl(m, 0.06, 1.7, { at: [-0.85, 0.42, -0.42], rot: [0, 0, -90], tone: 'ink' });   // the axle
        },

        ladder: function (m) {
            const spread = 17;                                                      // how far each side leans
            const length = 3.5, foot = Math.sin(rad(spread)) * length, peak = Math.cos(rad(spread)) * length;
            for (const x of [-0.75, 0.75]) {
                box(m, 0.12, length, 0.1, { at: [x, 0, foot], rot: [-spread, 0, 0], tone: 'mid' });     // front rails
                box(m, 0.08, length, 0.08, { at: [x, 0, -foot], rot: [spread, 0, 0], tone: 'mid' });    // back rails
            }
            for (let step = 1; step <= 3; step++) {
                const along = step * 0.8, p = rotate([0, along, 0], [-spread, 0, 0]);
                box(m, 1.5, 0.07, 0.5, { at: [0, p[1], foot + p[2] + 0.08], tone: 'light' });           // steps
            }
            box(m, 1.75, 0.1, 0.75, { at: [0, peak - 0.04, 0], tone: 'dark' });     // the top cap
            box(m, 0.06, 0.06, foot * 1.25, { at: [-0.75, peak * 0.45, 0], tone: 'ink' });            // the braces
            box(m, 0.06, 0.06, foot * 1.25, { at: [0.75, peak * 0.45, 0], tone: 'ink' });
        },

        webcam: function (m) {
            cyl(m, 0.95, 0.1, { tone: 'mid', sides: 36 });                          // the base
            cyl(m, 0.1, 1.5, { at: [0, 0.1, 0], tone: 'dark' });                    // the stalk
            box(m, 1.9, 0.62, 0.62, { at: [0, 1.6, 0], tone: 'dark' });             // the camera
            cyl(m, 0.24, 0.16, { at: [0, 1.91, 0.31], rot: [90, 0, 0], tone: 'ink', cap: 'screen' });  // the lens
            cyl(m, 0.05, 0.03, { at: [0.6, 1.91, 0.31], rot: [90, 0, 0], tone: 'plate' });             // the light
            box(m, 0.5, 0.12, 0.5, { at: [0, 1.48, 0], tone: 'mid' });              // the hinge under it
        },

        scanner: function (m) {
            box(m, 3.3, 0.5, 2.3, { tone: 'plate' });                               // the body
            box(m, 2.8, 0.012, 1.8, { at: [0, 0.5, 0], tone: 'screen' });           // the glass
            box(m, 3.3, 0.12, 2.3, { at: [0, 0.5, -1.15], shift: [0, 0, 1.15], rot: [-52, 0, 0], tone: 'light' });   // the lid, hinged at the back
            box(m, 0.7, 0.03, 0.16, { at: [1.1, 0.5, 1.0], tone: 'mid' });          // buttons along the front
            cyl(m, 0.07, 0.03, { at: [0.45, 0.5, 1.0], tone: 'dark' });
        },

        tablet: function (m) {
            cyl(m, 0.95, 0.1, { tone: 'mid', sides: 36 });                          // the base
            box(m, 0.22, 1.5, 0.16, { at: [0, 0.1, -0.2], rot: [-12, 0, 0], tone: 'dark' });    // the arm
            const tilt = [-22, 0, 0];
            box(m, 1.75, 2.45, 0.1, { at: [0, 0.75, 0.42], rot: tilt, tone: 'dark' });          // the tablet
            const face = rotate([0, 0.12, 0.055], tilt);
            box(m, 1.5, 2.2, 0.01, { at: [0, 0.75 + face[1], 0.42 + face[2]], rot: tilt, tone: 'screen' });
        },

        reel: function (m) {
            const axle = 1.25;
            cyl(m, 0.78, 0.9, { at: [-0.45, axle, 0], rot: [0, 0, -90], tone: 'dark', sides: 32 });           // the cord, wound up
            cyl(m, 1.12, 0.07, { at: [-0.52, axle, 0], rot: [0, 0, -90], tone: 'plate', sides: 36 });         // the two cheeks
            cyl(m, 1.12, 0.07, { at: [0.45, axle, 0], rot: [0, 0, -90], tone: 'plate', sides: 36 });
            cyl(m, 0.2, 0.06, { at: [0.52, axle, 0], rot: [0, 0, -90], tone: 'mid' });                        // the hub
            box(m, 0.12, 0.3, 0.12, { at: [0.6, axle + 0.55, 0.55], tone: 'ink' });                           // the winding knob
            for (const x of [-0.68, 0.68]) {
                box(m, 0.08, 2.55, 0.08, { at: [x, 0, 0], tone: 'mid' });             // the stand
                box(m, 0.08, 0.08, 1.9, { at: [x, 0, 0], tone: 'mid' });
            }
            box(m, 1.44, 0.1, 0.1, { at: [0, 2.5, 0], tone: 'dark' });              // the carrying handle
            box(m, 0.16, 0.16, 0.24, { at: [0.2, 0.55, 0.78], tone: 'plate' });     // the plug, hanging at the front
            cyl(m, 0.03, 0.5, { at: [0.2, 0.68, 0.74], tone: 'ink', sides: 8 });
        },
    };

    // Builds the mesh for a picture. An unknown name gets the plain box.
    function build(shape) {
        const mesh = new Mesh();
        (Object.prototype.hasOwnProperty.call(MODELS, shape) ? MODELS[shape] : MODELS.box)(mesh);
        return mesh;
    }

    // The model standing on a round stand, like something on show.
    function buildOnStand(shape) {
        const mesh = build(shape), b = bounds(mesh);
        const reach = Math.max(Math.abs(b.min[0]), Math.abs(b.max[0]), Math.abs(b.min[2]), Math.abs(b.max[2]));
        const depth = Math.hypot(reach, reach) * 0.86 + 0.25;
        cyl(mesh, depth, 0.1, { at: [0, -0.1, 0], tone: 'plate', sides: 56 });
        return mesh;
    }

    /* ------------------------------------------------------------------ viewer */

    const FACE_VERTEX = [
        'attribute vec3 aPosition; attribute vec3 aNormal; attribute vec3 aColour;',
        'uniform mat4 uProjection; uniform mat4 uView;',
        'varying vec3 vColour;',
        'void main() {',
        '  vec3 n = normalize(mat3(uView) * aNormal);',
        '  float lit = max(dot(n, normalize(vec3(-0.3, 0.62, 0.72))), 0.0);',
        '  vColour = aColour * (0.62 + 0.38 * lit);',
        '  gl_Position = uProjection * uView * vec4(aPosition, 1.0);',
        '}',
    ].join('\n');
    const FACE_FRAGMENT = 'precision mediump float; varying vec3 vColour; void main() { gl_FragColor = vec4(vColour, 1.0); }';
    const LINE_VERTEX = [
        'attribute vec3 aPosition;',
        'uniform mat4 uProjection; uniform mat4 uView; uniform vec2 uNudge;',
        'void main() {',
        '  gl_Position = uProjection * uView * vec4(aPosition, 1.0);',
        '  gl_Position.xy += uNudge * gl_Position.w;',
        '}',
    ].join('\n');
    const LINE_FRAGMENT = 'precision mediump float; uniform vec3 uInk; void main() { gl_FragColor = vec4(uInk, 1.0); }';

    function perspective(fieldOfView, aspect, near, far) {
        const f = 1 / Math.tan(fieldOfView / 2), range = 1 / (near - far);
        return new Float32Array([f / aspect, 0, 0, 0, 0, f, 0, 0, 0, 0, (far + near) * range, -1, 0, 0, 2 * far * near * range, 0]);
    }
    function multiply(a, b) {
        const out = new Float32Array(16);
        for (let column = 0; column < 4; column++) {
            for (let row = 0; row < 4; row++) {
                out[column * 4 + row] = a[row] * b[column * 4] + a[4 + row] * b[column * 4 + 1] + a[8 + row] * b[column * 4 + 2] + a[12 + row] * b[column * 4 + 3];
            }
        }
        return out;
    }
    function translation(x, y, z) { return new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, y, z, 1]); }
    function rotationX(a) { const c = Math.cos(a), s = Math.sin(a); return new Float32Array([1, 0, 0, 0, 0, c, s, 0, 0, -s, c, 0, 0, 0, 0, 1]); }
    function rotationY(a) { const c = Math.cos(a), s = Math.sin(a); return new Float32Array([c, 0, -s, 0, 0, 1, 0, 0, s, 0, c, 0, 0, 0, 0, 1]); }

    const START = { turn: -0.62, tilt: 0.36 };
    const FIELD_OF_VIEW = rad(28);

    // options.still   draw only: no dragging, no keys, no turning by itself
    // options.size    { width, height } in CSS pixels, for a canvas that is not on the page
    // options.stand   false to leave out the round stand
    // options.weight  how heavy the ink edges are (0.5 by default; less for small pictures)
    function Viewer(canvas, options) {
        const self = this;
        options = options || {};
        this.canvas = canvas;
        this.size = options.size || null;
        this.stand = options.stand !== false;
        this.weight = options.weight || 0.5;
        this.turn = START.turn;
        this.tilt = START.tilt;
        this.touched = false;
        this.frame = 0;

        const gl = this.gl = canvas.getContext('webgl', { antialias: true, alpha: true });
        if (!gl) {
            canvas.setAttribute('data-viewer', 'unsupported');
            return;
        }
        this.faces = this.program(FACE_VERTEX, FACE_FRAGMENT);
        this.edges = this.program(LINE_VERTEX, LINE_FRAGMENT);
        this.buffers = { positions: gl.createBuffer(), normals: gl.createBuffer(), colours: gl.createBuffer(), lines: gl.createBuffer() };
        gl.enable(gl.DEPTH_TEST);
        gl.depthFunc(gl.LEQUAL);
        gl.clearColor(0, 0, 0, 0);

        this.show(canvas.getAttribute('data-shape') || 'box');
        canvas.setAttribute('data-viewer', 'ready');
        if (options.still) return;

        // Turning it: mouse, touch or pen.
        let last = null;
        canvas.addEventListener('pointerdown', function (event) {
            last = { x: event.clientX, y: event.clientY };
            self.touched = true;
            canvas.setPointerCapture(event.pointerId);
        });
        canvas.addEventListener('pointermove', function (event) {
            if (!last) return;
            self.turnBy((event.clientX - last.x) * 0.012, (event.clientY - last.y) * 0.012);
            last = { x: event.clientX, y: event.clientY };
        });
        const release = function () { last = null; };
        canvas.addEventListener('pointerup', release);
        canvas.addEventListener('pointercancel', release);

        // Turning it from the keyboard.
        canvas.addEventListener('keydown', function (event) {
            const steps = { ArrowLeft: [-0.2, 0], ArrowRight: [0.2, 0], ArrowUp: [0, 0.12], ArrowDown: [0, -0.12] };
            if (steps[event.key]) {
                self.touched = true;
                self.turnBy(steps[event.key][0], steps[event.key][1]);
                event.preventDefault();
            } else if (event.key === 'Home') {
                self.touched = true;
                self.turn = START.turn;
                self.tilt = START.tilt;
                self.draw();
                event.preventDefault();
            }
        });

        // Keep the drawing sharp when the canvas changes size.
        if (typeof ResizeObserver !== 'undefined') {
            new ResizeObserver(function () { self.draw(); }).observe(canvas);
        }

        // It turns slowly by itself until someone takes hold of it, unless the
        // device asks for less motion.
        const still = root.matchMedia && root.matchMedia('(prefers-reduced-motion: reduce)').matches;
        if (!still && canvas.getAttribute('data-spin') !== 'off') {
            let before = null;
            const spin = function (now) {
                if (self.touched) return;
                if (before !== null && !document.hidden) {
                    self.turn += Math.min(now - before, 100) * 0.00028;
                    self.draw();
                }
                before = now;
                self.frame = requestAnimationFrame(spin);
            };
            this.frame = requestAnimationFrame(spin);
        }
    }

    Viewer.prototype.program = function (vertexSource, fragmentSource) {
        const gl = this.gl, program = gl.createProgram();
        for (const part of [[gl.VERTEX_SHADER, vertexSource], [gl.FRAGMENT_SHADER, fragmentSource]]) {
            const shader = gl.createShader(part[0]);
            gl.shaderSource(shader, part[1]);
            gl.compileShader(shader);
            if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader));
            gl.attachShader(program, shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
        return program;
    };

    // Swaps in another picture.
    Viewer.prototype.show = function (shape) {
        const gl = this.gl;
        if (!gl) return;
        const mesh = this.stand ? buildOnStand(shape) : build(shape), b = bounds(mesh);
        this.centre = [(b.min[0] + b.max[0]) / 2, (b.min[1] + b.max[1]) / 2, (b.min[2] + b.max[2]) / 2];
        this.radius = reach(mesh, this.centre);
        this.faceCount = mesh.positions.length / 3;
        this.lineCount = mesh.lines.length / 3;
        const fill = function (buffer, values) {
            gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
            gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(values), gl.STATIC_DRAW);
        };
        fill(this.buffers.positions, mesh.positions);
        fill(this.buffers.normals, mesh.normals);
        fill(this.buffers.colours, mesh.colours);
        fill(this.buffers.lines, mesh.lines);
        this.shape = shape;
        this.draw();
    };

    Viewer.prototype.turnBy = function (turn, tilt) {
        this.turn += turn;
        this.tilt = Math.max(-0.12, Math.min(1.25, this.tilt + tilt));
        this.draw();
    };

    Viewer.prototype.draw = function () {
        const gl = this.gl, canvas = this.canvas;
        if (!gl) return;

        const scale = Math.min(root.devicePixelRatio || 1, 2);
        const cssWidth = this.size ? this.size.width : canvas.clientWidth, cssHeight = this.size ? this.size.height : canvas.clientHeight;
        const width = Math.max(1, Math.round(cssWidth * scale)), height = Math.max(1, Math.round(cssHeight * scale));
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }
        gl.viewport(0, 0, width, height);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);

        // Stand back far enough for the whole model to fit, whichever way it is turned.
        const aspect = width / height;
        const half = Math.atan(Math.tan(FIELD_OF_VIEW / 2) * Math.min(1, aspect));
        const distance = this.radius / Math.sin(half) * 1.04;
        const projection = perspective(FIELD_OF_VIEW, aspect, Math.max(0.1, distance - this.radius * 1.2), distance + this.radius * 1.2);
        const view = multiply(translation(0, 0, -distance),
            multiply(rotationX(this.tilt), multiply(rotationY(this.turn), translation(-this.centre[0], -this.centre[1], -this.centre[2]))));

        const attribute = function (program, name, buffer) {
            const location = gl.getAttribLocation(program, name);
            gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
            gl.enableVertexAttribArray(location);
            gl.vertexAttribPointer(location, 3, gl.FLOAT, false, 0, 0);
        };

        // Faces first, pushed back a touch so the edges on top of them stay crisp.
        gl.useProgram(this.faces);
        gl.uniformMatrix4fv(gl.getUniformLocation(this.faces, 'uProjection'), false, projection);
        gl.uniformMatrix4fv(gl.getUniformLocation(this.faces, 'uView'), false, view);
        attribute(this.faces, 'aPosition', this.buffers.positions);
        attribute(this.faces, 'aNormal', this.buffers.normals);
        attribute(this.faces, 'aColour', this.buffers.colours);
        gl.enable(gl.POLYGON_OFFSET_FILL);
        gl.polygonOffset(1, 1);
        gl.drawArrays(gl.TRIANGLES, 0, this.faceCount);
        gl.disable(gl.POLYGON_OFFSET_FILL);

        // Edges, drawn a few times a fraction of a pixel apart to give them weight.
        gl.useProgram(this.edges);
        gl.uniformMatrix4fv(gl.getUniformLocation(this.edges, 'uProjection'), false, projection);
        gl.uniformMatrix4fv(gl.getUniformLocation(this.edges, 'uView'), false, view);
        gl.uniform3f(gl.getUniformLocation(this.edges, 'uInk'), 0.055, 0.07, 0.086);
        attribute(this.edges, 'aPosition', this.buffers.lines);
        const nudge = gl.getUniformLocation(this.edges, 'uNudge'), step = this.weight * scale;
        for (const offset of [[-step, -step], [step, -step], [-step, step], [step, step]]) {
            gl.uniform2f(nudge, offset[0] / width, offset[1] / height);
            gl.drawArrays(gl.LINES, 0, this.lineCount);
        }
    };

    /* --------------------------------------------------------------- thumbnails
       A list can have any number of small pictures, but a browser only allows a
       handful of WebGL canvases on one page. So one hidden canvas draws each
       model in turn, and the result is copied into an ordinary 2D canvas. */

    function paintThumbnails(canvases) {
        if (!canvases.length) return;
        const stage = document.createElement('canvas');
        const painter = new Viewer(stage, { still: true, stand: false, weight: 0.2, size: { width: 64, height: 48 } });
        if (!painter.gl) {
            canvases.forEach(function (canvas) { canvas.setAttribute('data-viewer', 'unsupported'); });
            return;
        }
        canvases.forEach(function (canvas) {
            painter.size = { width: canvas.clientWidth || 64, height: canvas.clientHeight || 48 };
            painter.show(canvas.getAttribute('data-thumb') || 'box');
            canvas.width = stage.width;
            canvas.height = stage.height;
            canvas.getContext('2d').drawImage(stage, 0, 0);
            canvas.setAttribute('data-viewer', 'ready');
        });

        // Hand the WebGL canvas back now that the copies are made.
        const release = painter.gl.getExtension('WEBGL_lose_context');
        if (release) release.loseContext();
    }

    /* -------------------------------------------------------------------- page */

    const api = { MODELS: MODELS, TONES: TONES, Mesh: Mesh, box: box, cyl: cyl, rotate: rotate, bounds: bounds, reach: reach, build: build, buildOnStand: buildOnStand, Viewer: Viewer, paintThumbnails: paintThumbnails, viewers: [] };

    if (typeof document !== 'undefined') {
        const start = function () {
            document.querySelectorAll('canvas[data-shape]').forEach(function (canvas) {
                const viewer = new Viewer(canvas);
                api.viewers.push(viewer);

                // data-follows="#some-select": show whatever picture that list has chosen.
                const list = canvas.getAttribute('data-follows') && document.querySelector(canvas.getAttribute('data-follows'));
                if (list) {
                    const follow = function () { viewer.show(list.value || 'box'); };
                    list.addEventListener('change', follow);
                    follow();
                }
            });
            paintThumbnails(Array.prototype.slice.call(document.querySelectorAll('canvas[data-thumb]')));
        };
        if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
        else start();
    }

    if (typeof module !== 'undefined' && module.exports) module.exports = api;
    else root.EquipmentViewer = api;
})(typeof window !== 'undefined' ? window : globalThis);