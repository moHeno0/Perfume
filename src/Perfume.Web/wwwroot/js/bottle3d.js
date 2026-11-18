import * as THREE from '/lib/vendor/three/build/three.module.js';

const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;
const DISPLAY_FONT = '"Instrument Serif", Georgia, serif';

/* ============================== textures ============================== */

function roundedRect(g, x, y, w, h, r) {
    g.beginPath();
    g.moveTo(x + r, y);
    g.arcTo(x + w, y, x + w, y + h, r);
    g.arcTo(x + w, y + h, x, y + h, r);
    g.arcTo(x, y + h, x, y, r);
    g.arcTo(x, y, x + w, y, r);
    g.closePath();
}

function labelTexture(title, subtitle) {
    const c = document.createElement('canvas');
    c.width = 1024; c.height = 512;
    const g = c.getContext('2d');

    g.fillStyle = '#0f0d0a';
    g.fillRect(0, 0, c.width, c.height);
    g.strokeStyle = '#c9a45c';
    g.lineWidth = 6;
    g.strokeRect(26, 26, c.width - 52, c.height - 52);
    g.lineWidth = 2;
    g.strokeRect(44, 44, c.width - 88, c.height - 88);

    g.fillStyle = '#e6c98b';
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    g.font = '400 128px ' + DISPLAY_FONT;
    g.fillText(title.toUpperCase(), c.width / 2, c.height / 2 - 36, c.width - 140);
    g.font = '400 46px ' + DISPLAY_FONT;
    g.fillText(subtitle.toUpperCase(), c.width / 2, c.height / 2 + 74, c.width - 140);

    const tex = new THREE.CanvasTexture(c);
    tex.colorSpace = THREE.SRGBColorSpace;
    tex.anisotropy = 8;
    return tex;
}

function plaqueTexture(title, subtitle) {
    const c = document.createElement('canvas');
    c.width = 1024; c.height = 512;
    const g = c.getContext('2d');

    roundedRect(g, 8, 8, c.width - 16, c.height - 16, 56);
    g.fillStyle = '#0c0a08';
    g.fill();
    g.strokeStyle = '#d8b369';
    g.lineWidth = 8;
    g.stroke();
    roundedRect(g, 36, 36, c.width - 72, c.height - 72, 40);
    g.lineWidth = 2;
    g.stroke();

    g.fillStyle = '#ecd29a';
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    g.font = '400 132px ' + DISPLAY_FONT;
    g.fillText(title.toUpperCase(), c.width / 2, c.height / 2 - 34, c.width - 150);
    g.font = '400 44px ' + DISPLAY_FONT;
    g.fillText(subtitle.toUpperCase(), c.width / 2, c.height / 2 + 78, c.width - 150);

    const tex = new THREE.CanvasTexture(c);
    tex.colorSpace = THREE.SRGBColorSpace;
    tex.anisotropy = 8;
    return tex;
}

function shadowTexture() {
    const c = document.createElement('canvas');
    c.width = c.height = 256;
    const g = c.getContext('2d');
    const grad = g.createRadialGradient(128, 128, 10, 128, 128, 128);
    grad.addColorStop(0, 'rgba(0,0,0,.7)');
    grad.addColorStop(1, 'rgba(0,0,0,0)');
    g.fillStyle = grad;
    g.fillRect(0, 0, 256, 256);
    return new THREE.CanvasTexture(c);
}

function starTexture() {
    const c = document.createElement('canvas');
    c.width = c.height = 128;
    const g = c.getContext('2d');

    const glow = g.createRadialGradient(64, 64, 0, 64, 64, 64);
    glow.addColorStop(0, 'rgba(255,255,255,1)');
    glow.addColorStop(0.16, 'rgba(255,255,255,.55)');
    glow.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = glow;
    g.fillRect(0, 0, 128, 128);

    const horizontal = g.createLinearGradient(0, 64, 128, 64);
    horizontal.addColorStop(0, 'rgba(255,255,255,0)');
    horizontal.addColorStop(0.5, 'rgba(255,255,255,.95)');
    horizontal.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = horizontal;
    g.fillRect(0, 62, 128, 4);

    const vertical = g.createLinearGradient(64, 0, 64, 128);
    vertical.addColorStop(0, 'rgba(255,255,255,0)');
    vertical.addColorStop(0.5, 'rgba(255,255,255,.95)');
    vertical.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = vertical;
    g.fillRect(62, 0, 4, 128);

    return new THREE.CanvasTexture(c);
}

/* ============================ environments ============================ */

function panel(scene, w, h, x, y, z, color, intensity) {
    const m = new THREE.Mesh(
        new THREE.PlaneGeometry(w, h),
        new THREE.MeshBasicMaterial({ color: color.clone().multiplyScalar(intensity), side: THREE.DoubleSide })
    );
    m.position.set(x, y, z);
    m.lookAt(0, 0, 0);
    scene.add(m);
}

function toEnvironment(renderer, scene, sigma) {
    const pmrem = new THREE.PMREMGenerator(renderer);
    const target = pmrem.fromScene(scene, sigma);
    pmrem.dispose();
    return target.texture;
}

function buildClassicEnvironment(renderer) {
    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x0a0908);
    const warm = new THREE.Color(1, 0.95, 0.88);

    panel(scene, 7, 3, -7, 4, 4, warm, 7);
    panel(scene, 3, 8, 8, 2, -2, warm, 5);
    panel(scene, 9, 2, 0, 8, 0, warm, 6);
    panel(scene, 4, 4, 0, -1, 8, warm, 2.5);

    return toEnvironment(renderer, scene, 0.04);
}

// A "jewellery display" studio: dozens of small hot light panels so every facet flashes as it turns.
function buildDiamondEnvironment(renderer) {
    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x06050a);

    let seed = 11;
    const rand = () => (seed = (seed * 16807) % 2147483647) / 2147483647;

    const warm = new THREE.Color(1, 0.86, 0.66);
    const cool = new THREE.Color(0.68, 0.84, 1);
    const white = new THREE.Color(1, 1, 1);

    // large soft key lights
    panel(scene, 8, 3, -7, 5, 5, white, 6);
    panel(scene, 3, 9, 9, 2, -2, cool, 5);
    panel(scene, 10, 2, 0, 9, 0, warm, 7);

    // many small, intense sparks
    for (let i = 0; i < 52; i++) {
        const theta = rand() * Math.PI * 2;
        const phi = Math.acos(2 * rand() - 1);
        const radius = 9;
        const color = rand() > 0.5 ? warm : (rand() > 0.5 ? cool : white);

        panel(
            scene,
            0.5 + rand() * 2.2,
            0.35 + rand() * 1.8,
            radius * Math.sin(phi) * Math.cos(theta),
            radius * Math.cos(phi),
            radius * Math.sin(phi) * Math.sin(theta),
            color,
            4 + rand() * 12
        );
    }

    return toEnvironment(renderer, scene, 0.015);
}

/* =============================== bottles =============================== */

function buildClassicBottle(liquidColor, title, subtitle) {
    const group = new THREE.Group();

    const pts = [new THREE.Vector2(0, 0), new THREE.Vector2(0.88, 0)];
    for (let i = 1; i <= 8; i++) {
        const t = i / 8;
        pts.push(new THREE.Vector2(0.88 + 0.12 * Math.sin(t * Math.PI / 2), 0.12 - 0.12 * Math.cos(t * Math.PI / 2)));
    }
    pts.push(new THREE.Vector2(1.0, 2.0));
    for (let i = 1; i <= 24; i++) {
        const t = i / 24;
        pts.push(new THREE.Vector2(0.28 + 0.72 * Math.cos(t * Math.PI / 2), 2.0 + 0.68 * Math.sin(t * Math.PI / 2)));
    }
    pts.push(new THREE.Vector2(0.27, 2.95));

    const liquidPts = [
        new THREE.Vector2(0, 0.2), new THREE.Vector2(0.82, 0.2), new THREE.Vector2(0.9, 0.28),
        new THREE.Vector2(0.9, 1.85), new THREE.Vector2(0, 1.85)
    ];

    group.add(new THREE.Mesh(
        new THREE.LatheGeometry(liquidPts, 96),
        new THREE.MeshPhysicalMaterial({
            color: liquidColor, roughness: 0.12, metalness: 0,
            clearcoat: 0.6, clearcoatRoughness: 0.2,
            emissive: liquidColor.clone().multiplyScalar(0.18), side: THREE.DoubleSide
        })
    ));

    group.add(new THREE.Mesh(
        new THREE.LatheGeometry(pts, 128),
        new THREE.MeshPhysicalMaterial({
            color: 0xffffff, metalness: 0, roughness: 0.03,
            transmission: 1, thickness: 0.6, ior: 1.5,
            clearcoat: 1, clearcoatRoughness: 0.03, envMapIntensity: 1.5,
            side: THREE.DoubleSide
        })
    ));

    const gold = new THREE.MeshStandardMaterial({ color: 0xc9a45c, metalness: 1, roughness: 0.28, envMapIntensity: 1.7 });

    const collar = new THREE.Mesh(new THREE.CylinderGeometry(0.34, 0.34, 0.16, 48), gold);
    collar.position.y = 2.98;
    group.add(collar);

    const cap = new THREE.Mesh(new THREE.CylinderGeometry(0.44, 0.48, 0.66, 64), gold);
    cap.position.y = 3.37;
    group.add(cap);

    const capTop = new THREE.Mesh(new THREE.CylinderGeometry(0.3, 0.44, 0.08, 64), gold);
    capTop.position.y = 3.74;
    group.add(capTop);

    const label = new THREE.Mesh(
        new THREE.CylinderGeometry(1.012, 1.012, 0.95, 64, 1, true, -Math.PI * 0.42, Math.PI * 0.84),
        new THREE.MeshStandardMaterial({ map: labelTexture(title, subtitle), roughness: 0.55, metalness: 0.25 })
    );
    label.position.y = 1.0;
    group.add(label);

    return {
        group, baseY: -1.9, camY: 0.4, camZ: 9.5, zoomLookY: 0.7, floatAmp: 0.05, shadowY: -0.02,
        dust: { count: 140, color: 0xe6c98b, size: 0.035 },
        lights: [new THREE.DirectionalLight(0xfff1d6, 1.3)],
        update() { /* static */ }
    };
}

// Lathe with more sides, then every other side pulled inwards: a star-cut faceted solid.
function starCut(geometry, ringsPerSegment, segments, factor) {
    const pos = geometry.attributes.position;
    for (let i = 1; i <= segments; i += 2) {
        for (let j = 0; j < ringsPerSegment; j++) {
            const idx = i * ringsPerSegment + j;
            pos.setX(idx, pos.getX(idx) * factor);
            pos.setZ(idx, pos.getZ(idx) * factor);
        }
    }
    pos.needsUpdate = true;
    geometry.computeVertexNormals();
}

function buildDiamondBottle(liquidColor, title, subtitle) {
    const group = new THREE.Group();

    // Diamond-like crystal: strong refraction (three.js caps IOR at 2.333), thin-film "fire", flat facets.
    const crystal = new THREE.MeshPhysicalMaterial({
        color: 0xffffff, metalness: 0, roughness: 0,
        transmission: 1, thickness: 2.0, ior: 2.33,
        iridescence: 0.75, iridescenceIOR: 1.9, iridescenceThicknessRange: [180, 520],
        clearcoat: 1, clearcoatRoughness: 0, specularIntensity: 1,
        envMapIntensity: 2.4,
        attenuationColor: new THREE.Color(0xe8f2ff), attenuationDistance: 4,
        flatShading: true, side: THREE.DoubleSide
    });

    const gold = new THREE.MeshStandardMaterial({ color: 0xd2ab5e, metalness: 1, roughness: 0.22, envMapIntensity: 2 });

    // ----- faceted body -----
    const bodyPts = [
        [0, 0], [0.9, 0], [1.02, 0.16], [1.06, 0.34], [1.06, 1.9],
        [0.98, 2.16], [0.78, 2.38], [0.46, 2.52], [0.34, 2.62], [0.34, 2.86]
    ].map(([x, y]) => new THREE.Vector2(x, y));

    const bodyGeometry = new THREE.LatheGeometry(bodyPts, 16);
    starCut(bodyGeometry, bodyPts.length, 16, 0.9);
    group.add(new THREE.Mesh(bodyGeometry, crystal));

    // ----- golden perfume inside -----
    const liquidPts = [
        [0, 0.3], [0.7, 0.3], [0.84, 0.4], [0.86, 0.5], [0.86, 1.7], [0, 1.7]
    ].map(([x, y]) => new THREE.Vector2(x, y));

    group.add(new THREE.Mesh(
        new THREE.LatheGeometry(liquidPts, 64),
        new THREE.MeshPhysicalMaterial({
            color: liquidColor, roughness: 0.08, metalness: 0,
            clearcoat: 0.8, clearcoatRoughness: 0.1, envMapIntensity: 1.2,
            emissive: liquidColor.clone().multiplyScalar(0.28), side: THREE.DoubleSide
        })
    ));

    // ----- gold collar and base ring -----
    const collarLow = new THREE.Mesh(new THREE.CylinderGeometry(0.37, 0.37, 0.08, 16), gold);
    collarLow.position.y = 2.82;
    group.add(collarLow);

    const collarHigh = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.45, 0.2, 16), gold);
    collarHigh.position.y = 2.96;
    group.add(collarHigh);

    const plinth = new THREE.Mesh(new THREE.CylinderGeometry(1.14, 1.22, 0.14, 16), gold);
    plinth.position.y = -0.07;
    group.add(plinth);

    // ----- brilliant-cut diamond stopper -----
    const gemPts = [
        [0, 0], [0.4, 0.34], [0.78, 0.66], [0.78, 0.72], [0.62, 0.9], [0.46, 1.08], [0, 1.08]
    ].map(([x, y]) => new THREE.Vector2(x, y));

    const gemGeometry = new THREE.LatheGeometry(gemPts, 16);
    starCut(gemGeometry, gemPts.length, 16, 0.86);

    const gem = new THREE.Mesh(gemGeometry, crystal);
    gem.position.y = 3.0;
    group.add(gem);

    // ----- engraved gold plaque on the front -----
    const plaque = new THREE.Mesh(
        new THREE.PlaneGeometry(0.95, 0.475),
        new THREE.MeshStandardMaterial({
            map: plaqueTexture(title, subtitle), transparent: true,
            roughness: 0.4, metalness: 0.55, envMapIntensity: 1.5
        })
    );
    plaque.position.set(0, 1.1, 1.095);
    group.add(plaque);

    // ----- display pedestal -----
    const pedestal = new THREE.Mesh(
        new THREE.CylinderGeometry(1.75, 1.8, 0.3, 64),
        new THREE.MeshPhysicalMaterial({
            color: 0x0b0a0d, metalness: 0.9, roughness: 0.16,
            clearcoat: 1, clearcoatRoughness: 0.05, envMapIntensity: 1.6
        })
    );
    pedestal.position.y = -0.29;
    group.add(pedestal);

    const ring = new THREE.Mesh(new THREE.TorusGeometry(1.7, 0.03, 12, 96), gold);
    ring.rotation.x = Math.PI / 2;
    ring.position.y = -0.14;
    group.add(ring);

    // ----- twinkling stars attached to the facets -----
    const starMap = starTexture();
    const spots = [
        [0.35, 4.1, 0.45], [-0.5, 3.75, 0.4], [0.55, 3.55, -0.35], [-0.2, 4.05, -0.5], [0.0, 3.3, 0.8],
        [0.95, 2.2, 0.35], [-0.95, 2.05, 0.3], [0.7, 1.4, 0.85], [-0.6, 0.6, 0.9], [0.9, 0.5, -0.5]
    ];

    const sparkles = spots.map(([x, y, z], i) => {
        const material = new THREE.SpriteMaterial({
            map: starMap, color: 0xffffff, transparent: true, opacity: 0,
            blending: THREE.AdditiveBlending, depthWrite: false
        });
        const sprite = new THREE.Sprite(material);
        sprite.position.set(x, y, z);
        group.add(sprite);
        return { sprite, material, speed: 0.8 + (i % 4) * 0.35, phase: i * 1.7 };
    });

    const rim = new THREE.DirectionalLight(0xbcd6ff, 0.9);
    rim.position.set(-4, 3, -4);
    const key = new THREE.DirectionalLight(0xfff1d6, 1.4);
    key.position.set(3, 5, 4);

    return {
        group, baseY: -1.85, camY: 0.5, camZ: 11, zoomLookY: 1.2, floatAmp: 0, shadowY: -0.46,
        dust: { count: 90, color: 0xfff2d6, size: 0.03 },
        lights: [key, rim],
        update(t) {
            for (const s of sparkles) {
                if (reducedMotion) {
                    s.material.opacity = 0.35;
                    s.sprite.scale.setScalar(0.4);
                    continue;
                }
                const pulse = Math.pow(Math.max(0, Math.sin(t * s.speed + s.phase)), 8);
                s.material.opacity = pulse;
                s.material.rotation = t * 0.35 + s.phase;
                s.sprite.scale.setScalar(0.3 + pulse * 0.7);
            }
        }
    };
}

/* ================================ mount ================================ */

export function mountBottle(canvas) {
    const stage = canvas.closest('.pf-stage');
    const style = canvas.dataset.style === 'diamond' ? 'diamond' : 'classic';
    const liquidColor = new THREE.Color(canvas.dataset.liquid || '#c98a3b');
    const title = canvas.dataset.label || 'PERFUME';
    const subtitle = canvas.dataset.sub || 'EAU DE PARFUM';

    const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true, powerPreference: 'high-performance' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = style === 'diamond' ? 1.1 : 1.05;
    renderer.setClearColor(0x000000, 0);

    const scene = new THREE.Scene();
    scene.environment = style === 'diamond' ? buildDiamondEnvironment(renderer) : buildClassicEnvironment(renderer);

    const camera = new THREE.PerspectiveCamera(32, 1, 0.1, 60);

    const rig = style === 'diamond'
        ? buildDiamondBottle(liquidColor, title, subtitle)
        : buildClassicBottle(liquidColor, title, subtitle);

    rig.lights.forEach((light, i) => {
        if (i === 0 && style === 'classic') light.position.set(3, 5, 4);
        scene.add(light);
    });

    const bottle = rig.group;
    bottle.position.y = rig.baseY;
    scene.add(bottle);

    const shadow = new THREE.Mesh(
        new THREE.PlaneGeometry(4.6, 4.6),
        new THREE.MeshBasicMaterial({ map: shadowTexture(), transparent: true, depthWrite: false })
    );
    shadow.rotation.x = -Math.PI / 2;
    shadow.position.y = rig.baseY + rig.shadowY;
    scene.add(shadow);

    // ----- floating dust -----
    const count = rig.dust.count;
    const positions = new Float32Array(count * 3);
    const speeds = new Float32Array(count);
    for (let i = 0; i < count; i++) {
        positions[i * 3] = (Math.random() - 0.5) * 6.5;
        positions[i * 3 + 1] = (Math.random() - 0.5) * 6;
        positions[i * 3 + 2] = (Math.random() - 0.5) * 4 - 0.5;
        speeds[i] = 0.05 + Math.random() * 0.12;
    }
    const dustGeometry = new THREE.BufferGeometry();
    dustGeometry.setAttribute('position', new THREE.BufferAttribute(positions, 3));
    scene.add(new THREE.Points(dustGeometry, new THREE.PointsMaterial({
        size: rig.dust.size, color: rig.dust.color, transparent: true, opacity: 0.7, depthWrite: false
    })));

    // ----- interaction: drag to rotate, double-click to zoom in on the details -----
    let dragging = false, lastX = 0, velocity = 0, rotY = 0.6, tilt = 0, tiltTarget = 0;
    let zoom = 1, zoomTarget = 1, lookY = 0, lookTarget = 0, baseZ = rig.camZ;

    canvas.style.cursor = 'grab';
    canvas.addEventListener('pointerdown', (e) => {
        dragging = true; lastX = e.clientX;
        canvas.setPointerCapture(e.pointerId);
        canvas.style.cursor = 'grabbing';
        if (stage) stage.classList.add('is-touched');
    });
    canvas.addEventListener('pointermove', (e) => {
        const r = canvas.getBoundingClientRect();
        tiltTarget = ((e.clientY - r.top) / r.height - 0.5) * 0.35;
        if (dragging) {
            const dx = e.clientX - lastX;
            lastX = e.clientX;
            rotY += dx * 0.012;
            velocity = dx * 0.012;
        }
    });
    const endDrag = () => { dragging = false; canvas.style.cursor = 'grab'; };
    canvas.addEventListener('pointerup', endDrag);
    canvas.addEventListener('pointercancel', endDrag);
    canvas.addEventListener('pointerleave', () => { tiltTarget = 0; });

    canvas.addEventListener('dblclick', () => {
        const zoomedIn = zoomTarget < 1;
        zoomTarget = zoomedIn ? 1 : 0.58;
        lookTarget = zoomedIn ? 0 : rig.zoomLookY;
        if (stage) stage.classList.add('is-touched');
    });

    function resize() {
        const w = Math.max(canvas.clientWidth, 1);
        const h = Math.max(canvas.clientHeight, 1);
        renderer.setSize(w, h, false);
        camera.aspect = w / h;
        baseZ = camera.aspect < 0.85 ? rig.camZ / camera.aspect * 0.85 : rig.camZ;
        camera.updateProjectionMatrix();
    }
    new ResizeObserver(resize).observe(canvas);
    resize();

    // ----- loop (paused while off-screen) -----
    const clock = new THREE.Clock();
    let ready = false;

    function frame() {
        const dt = Math.min(clock.getDelta(), 0.05);
        const t = clock.elapsedTime;

        if (!dragging) {
            rotY += velocity;
            velocity *= 0.94;
            if (!reducedMotion) rotY += dt * (style === 'diamond' ? 0.38 : 0.45);
        }
        tilt += (tiltTarget - tilt) * 0.08;

        zoom += (zoomTarget - zoom) * 0.08;
        lookY += (lookTarget - lookY) * 0.08;
        camera.position.set(0, rig.camY, baseZ * zoom);
        camera.lookAt(0, lookY, 0);

        bottle.rotation.y = rotY;
        bottle.rotation.x = tilt;

        if (!reducedMotion) {
            bottle.position.y = rig.baseY + Math.sin(t * 0.9) * rig.floatAmp;

            const p = dustGeometry.attributes.position;
            for (let i = 0; i < count; i++) {
                let y = p.getY(i) + speeds[i] * dt;
                if (y > 3) y = -3;
                p.setY(i, y);
            }
            p.needsUpdate = true;
        }

        rig.update(t);
        renderer.render(scene, camera);

        if (!ready) {
            ready = true;
            if (stage) stage.classList.add('is-ready');
        }
    }

    const observer = new IntersectionObserver((entries) => {
        renderer.setAnimationLoop(entries[0].isIntersecting ? frame : null);
    }, { threshold: 0.05 });
    observer.observe(canvas);
}
