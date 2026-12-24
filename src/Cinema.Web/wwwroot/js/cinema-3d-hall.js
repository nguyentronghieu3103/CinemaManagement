/* ==========================================================================
   STORYLINE CINEMA — PHOTOREALISTIC 3D 360° AUDITORIUM (THREE.JS r160 WEBGL)
   - Physically-calibrated Bright House Lights <-> Dramatic Cinema Dimming
   - Procedural Velvet, Carpet & Acoustic Ribbed Wall Textures (zero lag)
   - Real Cinema Architecture: Stage Curtains, Glowing EXIT Signs, Row Markers,
     Dolby Atmos Wall/Ceiling Speakers, Projection Booth & Volumetric Light Cones
   - Smooth 3D Camera Flight + Full 360° Orbit & First-Person Look + Seat Picking
   ========================================================================== */
(function () {
    "use strict";

    // Demo auditorium (8 rows x 14 columns, last row Sweetbox) used when no real seat layout is supplied.
    function demoLayout() {
        const seats = [];
        ["A", "B", "C", "D", "E", "F", "G", "H"].forEach((label, idx) => {
            const isSweet = label === "H";
            for (let c = 1; c <= (isSweet ? 7 : 14); c++) {
                seats.push({
                    code: `${label}${String(c).padStart(2, "0")}`,
                    row: idx + 1,
                    column: isSweet ? c * 2 - 1 : c,
                    seatType: isSweet ? "Sweetbox" : (idx >= 4 && c >= 4 && c <= 11) ? "VIP" : "Standard"
                });
            }
        });
        return seats;
    }

    /* ==================== PROCEDURAL PBR TEXTURE GENERATORS ==================== */
    function makeCarpetTexture() {
        const c = document.createElement("canvas");
        c.width = 256; c.height = 256;
        const ctx = c.getContext("2d");
        ctx.fillStyle = "#1a1333";
        ctx.fillRect(0, 0, 256, 256);

        // Subtle luxury cinema geometric diamond carpet weave
        ctx.strokeStyle = "rgba(124, 58, 237, 0.18)";
        ctx.lineWidth = 2;
        for (let i = -256; i < 512; i += 32) {
            ctx.beginPath(); ctx.moveTo(i, 0); ctx.lineTo(i + 256, 256); ctx.stroke();
            ctx.beginPath(); ctx.moveTo(i + 256, 0); ctx.lineTo(i, 256); ctx.stroke();
        }
        // Micro carpet grain
        for (let i = 0; i < 2400; i++) {
            const x = Math.random() * 256, y = Math.random() * 256;
            ctx.fillStyle = Math.random() > 0.5 ? "rgba(255,255,255,0.035)" : "rgba(0,0,0,0.08)";
            ctx.fillRect(x, y, 2, 2);
        }
        const tex = new THREE.CanvasTexture(c);
        tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
        tex.repeat.set(10, 14);
        tex.colorSpace = THREE.SRGBColorSpace;
        return tex;
    }

    function makeAcousticWallTexture() {
        const c = document.createElement("canvas");
        c.width = 256; c.height = 256;
        const ctx = c.getContext("2d");
        ctx.fillStyle = "#161129";
        ctx.fillRect(0, 0, 256, 256);

        // Vertical acoustic fabric ribs with realistic shading
        for (let x = 0; x < 256; x += 16) {
            const g = ctx.createLinearGradient(x, 0, x + 16, 0);
            g.addColorStop(0, "#0b0816");
            g.addColorStop(0.2, "#241c42");
            g.addColorStop(0.75, "#1b1433");
            g.addColorStop(1, "#090612");
            ctx.fillStyle = g;
            ctx.fillRect(x, 0, 16, 256);
        }
        // Subtle horizontal acoustic seam
        ctx.fillStyle = "rgba(0,0,0,0.35)";
        ctx.fillRect(0, 126, 256, 4);

        const tex = new THREE.CanvasTexture(c);
        tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
        tex.repeat.set(12, 3);
        tex.colorSpace = THREE.SRGBColorSpace;
        return tex;
    }

    function makeVelvetTexture(baseHex, stitchAlpha = 0.12) {
        const c = document.createElement("canvas");
        c.width = 128; c.height = 128;
        const ctx = c.getContext("2d");
        ctx.fillStyle = baseHex;
        ctx.fillRect(0, 0, 128, 128);

        // Subtle tufted luxury cinema seat stitching
        ctx.strokeStyle = `rgba(0,0,0,${stitchAlpha + 0.1})`;
        ctx.lineWidth = 1.5;
        for (let y = 32; y < 128; y += 32) {
            ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(128, y); ctx.stroke();
        }
        // Velvet sheen gradient & micro-fiber noise
        const sheen = ctx.createLinearGradient(0, 0, 128, 128);
        sheen.addColorStop(0, "rgba(255,255,255,0.12)");
        sheen.addColorStop(0.5, "rgba(255,255,255,0.0)");
        sheen.addColorStop(1, "rgba(0,0,0,0.16)");
        ctx.fillStyle = sheen;
        ctx.fillRect(0, 0, 128, 128);

        for (let i = 0; i < 900; i++) {
            ctx.fillStyle = Math.random() > 0.5 ? "rgba(255,255,255,0.04)" : "rgba(0,0,0,0.06)";
            ctx.fillRect(Math.random() * 128, Math.random() * 128, 2, 2);
        }
        const tex = new THREE.CanvasTexture(c);
        tex.colorSpace = THREE.SRGBColorSpace;
        return tex;
    }

    function makeLabelTexture(text, bg, fg, w = 128, h = 64) {
        const c = document.createElement("canvas");
        c.width = w; c.height = h;
        const ctx = c.getContext("2d");
        ctx.fillStyle = bg;
        ctx.fillRect(0, 0, w, h);
        ctx.strokeStyle = fg;
        ctx.lineWidth = 4;
        ctx.strokeRect(4, 4, w - 8, h - 8);
        ctx.fillStyle = fg;
        ctx.font = `800 ${Math.round(h * 0.55)}px 'Plus Jakarta Sans', sans-serif`;
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        ctx.fillText(text, w / 2, h / 2 + 1);
        const tex = new THREE.CanvasTexture(c);
        tex.colorSpace = THREE.SRGBColorSpace;
        return tex;
    }

    class Storyline3DHall {
        constructor(container, options = {}) {
            this.container = container;
            this.movie = options.movie || { title: "STORYLINE IMAX", backdrop: "", format: "IMAX 3D" };
            this.soldSeats = new Set(options.soldSeats || []);
            this.heldSeats = new Set(options.heldSeats || []);
            this.accessibleSeats = new Set(options.accessibleSeats || []);
            this.pickedSeats = new Set(options.pickedSeats || []);
            this.setLayout(options.seats?.length ? options.seats : demoLayout(), options.columnCount);
            this.onSeatClick = options.onSeatClick || (() => {});
            this.onSeatHover = options.onSeatHover || (() => {});
            this.onModeChange = options.onModeChange || (() => {});

            this.mode = "overview";
            this.activeSeat = null;
            this.isDisposed = false;

            // Real-time house lighting (1.0 = BRIGHT pre-show house lights, 0.10 = Dramatic movie dark)
            this.lightLevel = 1.0;
            this.targetLightLevel = 1.0;
            this.trailerPlaying = true;
            this.dimTimer = null;

            // Camera state
            this.camPos = new THREE.Vector3(0, 9.4, 15.6);
            this.targetCamPos = new THREE.Vector3(0, 9.4, 15.6);
            this.lookAtPos = new THREE.Vector3(0, 3.3, -4.5);
            this.targetLookAt = new THREE.Vector3(0, 3.3, -4.5);

            // Overview 360° Orbit controls
            this.orbitAzimuth = 0;
            this.orbitPolar = 0.34;
            this.orbitDist = 17.0;
            this.orbitCenter = new THREE.Vector3(0, 2.9, 1.2);

            // First-person 360° head-look inside seat
            this.fpvYaw = 0;
            this.fpvPitch = 0;
            this.targetFpvYaw = 0;
            this.targetFpvPitch = 0;

            // Pointer / Raycaster
            this.raycaster = new THREE.Raycaster();
            this.pointer = new THREE.Vector2();
            this.seatMeshes = [];
            this.seatGroups = new Map();
            this.hoveredSeat = null;
            this.isDragging = false;
            this.dragMoved = false;
            this.lastPointer = { x: 0, y: 0 };

            this.initScene();
            this.buildAuditorium();
            this.buildAnimatedScreen();
            this.buildSeats();
            this.bindEvents();
            this.updateOverviewCameraTarget();
            this.camPos.copy(this.targetCamPos);
            this.lookAtPos.copy(this.targetLookAt);
            this.animate();
        }

        initScene() {
            const w = this.container.clientWidth || 760;
            const h = this.container.clientHeight || 460;

            this.scene = new THREE.Scene();
            this.scene.background = new THREE.Color(0x0c081d);
            this.scene.fog = new THREE.FogExp2(0x0c081d, 0.011);

            this.camera = new THREE.PerspectiveCamera(56, w / h, 0.12, 95);

            this.renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: "high-performance" });
            this.renderer.setSize(w, h);
            this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
            this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
            this.renderer.toneMappingExposure = 1.24;
            this.renderer.shadowMap.enabled = true;
            this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;

            this.container.innerHTML = "";
            const canvas = this.renderer.domElement;
            canvas.style.width = "100%";
            canvas.style.height = "100%";
            canvas.style.display = "block";
            canvas.style.touchAction = "none";
            this.container.appendChild(canvas);

            // Physically calibrated Bright House Lights (Note: Three.js r160 uses decay=2 by default, so we set decay=1 for lush full-hall fill!)
            this.ambientLight = new THREE.AmbientLight(0xf3eeff, 0.95);
            this.scene.add(this.ambientLight);

            this.hemiLight = new THREE.HemisphereLight(0xfff6e5, 0x2c2052, 1.35);
            this.scene.add(this.hemiLight);

            // Warm overhead architectural key light casting soft shadows across tiered chairs
            this.keyLight = new THREE.DirectionalLight(0xfff2dc, 1.85);
            this.keyLight.position.set(5, 13, 9);
            this.keyLight.castShadow = true;
            this.keyLight.shadow.mapSize.width = 1024;
            this.keyLight.shadow.mapSize.height = 1024;
            this.keyLight.shadow.camera.near = 2;
            this.keyLight.shadow.camera.far = 38;
            this.keyLight.shadow.camera.left = -13;
            this.keyLight.shadow.camera.right = 13;
            this.keyLight.shadow.camera.top = 14;
            this.keyLight.shadow.camera.bottom = -14;
            this.keyLight.shadow.bias = -0.001;
            this.scene.add(this.keyLight);

            // 6 Warm Recessed Ceiling House Spotlights (bright when lights ON -> off when movie plays)
            this.ceilingLights = [];
            this.lightCones = [];
            const spotCoords = [
                [-5.2, 9.6, -2.5], [5.2, 9.6, -2.5],
                [-5.2, 9.6, 3.5],  [5.2, 9.6, 3.5],
                [-5.2, 9.6, 9.5],  [5.2, 9.6, 9.5]
            ];
            const coneGeo = new THREE.ConeGeometry(2.6, 7.5, 20, 1, true);
            spotCoords.forEach(([x, y, z]) => {
                const pl = new THREE.PointLight(0xffe8c2, 16.0, 24, 1.0);
                pl.position.set(x, y - 0.3, z);
                this.scene.add(pl);
                this.ceilingLights.push(pl);

                const coneMat = new THREE.MeshBasicMaterial({
                    color: 0xffe8c2,
                    transparent: true,
                    opacity: 0.055,
                    side: THREE.DoubleSide,
                    depthWrite: false,
                    blending: THREE.AdditiveBlending
                });
                const cone = new THREE.Mesh(coneGeo, coneMat);
                cone.position.set(x, y - 3.9, z);
                this.scene.add(cone);
                this.lightCones.push(coneMat);
            });

            // Cinema screen dynamic bounce light (illuminates the plush seats in front when house lights dim!)
            this.screenLight = new THREE.PointLight(0xb8a4ff, 22.0, 36, 1.0);
            this.screenLight.position.set(0, 4.7, -6.8);
            this.scene.add(this.screenLight);

            this.resizeObserver = new ResizeObserver(() => this.resize());
            this.resizeObserver.observe(this.container);
        }

        buildAuditorium() {
            const roomW = 20.6, roomH = 10.2, roomD = 28.0;
            const carpetTex = makeCarpetTexture();
            const wallTex = makeAcousticWallTexture();

            const wallMat = new THREE.MeshStandardMaterial({ map: wallTex, roughness: 0.82, metalness: 0.1 });
            const carpetMat = new THREE.MeshStandardMaterial({ map: carpetTex, roughness: 0.92, metalness: 0.04 });
            const ceilMat = new THREE.MeshStandardMaterial({ color: 0x0b0818, roughness: 0.88 });
            const curtainMat = new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#2b0d38", 0.22), roughness: 0.78 });

            // Front pit floor & raised dark stage apron under screen
            const frontFloor = new THREE.Mesh(new THREE.PlaneGeometry(roomW, 11.8), carpetMat);
            frontFloor.rotation.x = -Math.PI / 2;
            frontFloor.position.set(0, 0, -5.8);
            frontFloor.receiveShadow = true;
            this.scene.add(frontFloor);

            const stageApron = new THREE.Mesh(
                new THREE.BoxGeometry(17.8, 0.42, 1.8),
                new THREE.MeshStandardMaterial({ color: 0x110c22, roughness: 0.65, metalness: 0.2 })
            );
            stageApron.position.set(0, 0.21, -10.5);
            stageApron.receiveShadow = true;
            this.scene.add(stageApron);

            // Side, Front, Back walls & Coffered Ceiling
            const sideGeo = new THREE.PlaneGeometry(roomD, roomH);
            const leftWall = new THREE.Mesh(sideGeo, wallMat);
            leftWall.rotation.y = Math.PI / 2;
            leftWall.position.set(-roomW / 2, roomH / 2, 2.0);
            leftWall.receiveShadow = true;
            this.scene.add(leftWall);

            const rightWall = new THREE.Mesh(sideGeo, wallMat);
            rightWall.rotation.y = -Math.PI / 2;
            rightWall.position.set(roomW / 2, roomH / 2, 2.0);
            rightWall.receiveShadow = true;
            this.scene.add(rightWall);

            const frontWall = new THREE.Mesh(new THREE.PlaneGeometry(roomW, roomH), new THREE.MeshStandardMaterial({ color: 0x090614, roughness: 0.9 }));
            frontWall.position.set(0, roomH / 2, -11.7);
            this.scene.add(frontWall);

            const backWall = new THREE.Mesh(new THREE.PlaneGeometry(roomW, roomH), wallMat);
            backWall.rotation.y = Math.PI;
            backWall.position.set(0, roomH / 2, 15.8);
            this.scene.add(backWall);

            const ceiling = new THREE.Mesh(new THREE.PlaneGeometry(roomW, roomD), ceilMat);
            ceiling.rotation.x = Math.PI / 2;
            ceiling.position.set(0, roomH, 2.0);
            this.scene.add(ceiling);

            // Architectural Ceiling Acoustic Beams
            const beamMat = new THREE.MeshStandardMaterial({ color: 0x140e29, roughness: 0.8 });
            for (let z = -7; z <= 12; z += 4.6) {
                const b = new THREE.Mesh(new THREE.BoxGeometry(roomW, 0.34, 0.45), beamMat);
                b.position.set(0, roomH - 0.18, z);
                this.scene.add(b);
            }

            // Luxury Velvet Stage Curtains framing Left & Right of the IMAX Screen
            const curtainGeo = new THREE.CylinderGeometry(0.45, 0.55, 8.6, 12);
            [-8.4, -9.15, -9.85, 8.4, 9.15, 9.85].forEach(cx => {
                const dr = new THREE.Mesh(curtainGeo, curtainMat);
                dr.position.set(cx, 4.5, -11.05);
                this.scene.add(dr);
            });

            // Glowing Green EXIT Signs above front-left & front-right exit doors
            const exitTex = makeLabelTexture("EXIT", "#042f1a", "#34d399", 128, 56);
            const exitMat = new THREE.MeshBasicMaterial({ map: exitTex });
            const doorMat = new THREE.MeshStandardMaterial({ color: 0x110e1f, roughness: 0.6, metalness: 0.3 });
            [-1, 1].forEach(side => {
                const door = new THREE.Mesh(new THREE.BoxGeometry(0.18, 2.35, 1.35), doorMat);
                door.position.set(side * (roomW / 2 - 0.1), 1.18, -8.8);
                this.scene.add(door);

                const sign = new THREE.Mesh(new THREE.PlaneGeometry(0.88, 0.38), exitMat);
                sign.rotation.y = side === -1 ? Math.PI / 2 : -Math.PI / 2;
                sign.position.set(side * (roomW / 2 - 0.22), 2.65, -8.8);
                this.scene.add(sign);
            });

            // Cosmic Galaxy Acoustic Wall Sconces + Dolby Atmos Wall Surround Speakers
            const sconceGeo = new THREE.BoxGeometry(0.09, 3.6, 0.14);
            const spkGeo = new THREE.BoxGeometry(0.36, 0.62, 0.44);
            const spkMat = new THREE.MeshStandardMaterial({ color: 0x0b0914, roughness: 0.45, metalness: 0.5 });

            for (let z = -6.8; z <= 12.2; z += 3.15) {
                const isPink = Math.round(z) % 2 === 0;
                const ledMat = new THREE.MeshBasicMaterial({ color: isPink ? 0xec4899 : 0x8b5cf6 });

                [-1, 1].forEach(side => {
                    const sc = new THREE.Mesh(sconceGeo, ledMat);
                    sc.position.set(side * (roomW / 2 - 0.16), 4.7, z);
                    this.scene.add(sc);

                    // Mounted Dolby Atmos surround speaker tilted slightly downward toward audience
                    if (z > -5 && z < 11) {
                        const spk = new THREE.Mesh(spkGeo, spkMat);
                        spk.position.set(side * (roomW / 2 - 0.32), 6.5, z + 1.5);
                        spk.rotation.z = side * 0.22;
                        this.scene.add(spk);
                    }
                });
            }

            // Back Projection Booth Glass Window (visible when you rotate 360° behind you!)
            const boothFrame = new THREE.Mesh(new THREE.BoxGeometry(5.4, 1.6, 0.25), spkMat);
            boothFrame.position.set(0, 7.2, 15.65);
            this.scene.add(boothFrame);

            const boothGlass = new THREE.Mesh(
                new THREE.PlaneGeometry(4.8, 1.15),
                new THREE.MeshBasicMaterial({ color: 0x1e293b })
            );
            boothGlass.rotation.y = Math.PI;
            boothGlass.position.set(0, 7.2, 15.5);
            this.scene.add(boothGlass);

            // Recessed Ceiling Downlight Fixtures
            this.fixtureMat = new THREE.MeshBasicMaterial({ color: 0xfff5db });
            const fixGeo = new THREE.CylinderGeometry(0.32, 0.32, 0.08, 18);
            [[-5.2, -2.5], [5.2, -2.5], [-5.2, 3.5], [5.2, 3.5], [-5.2, 9.5], [5.2, 9.5]].forEach(([x, z]) => {
                const f = new THREE.Mesh(fixGeo, this.fixtureMat);
                f.position.set(x, roomH - 0.06, z);
                this.scene.add(f);
            });

            // Starlight ceiling points
            const starCount = 160;
            const starPos = new Float32Array(starCount * 3);
            for (let i = 0; i < starCount; i++) {
                starPos[i * 3] = (Math.random() - 0.5) * (roomW - 2);
                starPos[i * 3 + 1] = roomH - 0.1;
                starPos[i * 3 + 2] = -9 + Math.random() * 23;
            }
            const starGeo = new THREE.BufferGeometry();
            starGeo.setAttribute("position", new THREE.BufferAttribute(starPos, 3));
            this.scene.add(new THREE.Points(starGeo, new THREE.PointsMaterial({ color: 0xd8b4fe, size: 0.12, transparent: true, opacity: 0.8 })));

            // Projector light beam (glows dramatically when house lights dim!)
            const beamGeo = new THREE.ConeGeometry(4.6, 25.0, 28, 1, true);
            this.beamMat = new THREE.MeshBasicMaterial({
                color: 0xa78bfa,
                transparent: true,
                opacity: 0.015,
                side: THREE.DoubleSide,
                depthWrite: false,
                blending: THREE.AdditiveBlending
            });
            const beam = new THREE.Mesh(beamGeo, this.beamMat);
            beam.rotation.x = Math.PI / 2 - 0.12;
            beam.position.set(0, 6.2, 2.6);
            this.scene.add(beam);
        }

        buildAnimatedScreen() {
            const frameW = 15.6, frameH = 6.8;

            const frame = new THREE.Mesh(
                new THREE.BoxGeometry(frameW + 0.65, frameH + 0.65, 0.3),
                new THREE.MeshStandardMaterial({ color: 0x05040a, roughness: 0.5, metalness: 0.35 })
            );
            frame.position.set(0, 4.45, -11.2);
            this.scene.add(frame);

            // Soft violet-cyan ambient halo behind the screen bezel
            const halo = new THREE.Mesh(
                new THREE.PlaneGeometry(frameW + 1.5, frameH + 1.5),
                new THREE.MeshBasicMaterial({
                    color: 0x7c3aed,
                    transparent: true,
                    opacity: 0.28,
                    blending: THREE.AdditiveBlending
                })
            );
            halo.position.set(0, 4.45, -11.38);
            this.scene.add(halo);

            // Curved IMAX screen mesh
            const screenGeo = new THREE.PlaneGeometry(frameW, frameH, 32, 1);
            const pos = screenGeo.attributes.position;
            for (let i = 0; i < pos.count; i++) {
                const x = pos.getX(i);
                const nx = x / (frameW / 2);
                pos.setZ(i, nx * nx * 0.7);
            }
            screenGeo.computeVertexNormals();

            this.screenCanvas = document.createElement("canvas");
            this.screenCanvas.width = 1024;
            this.screenCanvas.height = 480;
            this.screenCtx = this.screenCanvas.getContext("2d");
            this.screenTex = new THREE.CanvasTexture(this.screenCanvas);
            this.screenTex.colorSpace = THREE.SRGBColorSpace;

            this.backdropLoaded = false;
            // A WebGL canvas texture can only use origin-clean pixels. For a remote
            // poster use the screen's built-in artwork instead of requesting it as a texture.
            const backdrop = this.movie.backdrop && URL.canParse(this.movie.backdrop, document.baseURI)
                ? new URL(this.movie.backdrop, document.baseURI)
                : null;
            if (backdrop?.origin === window.location.origin) {
                this.backdropImg = new Image();
                this.backdropImg.crossOrigin = "anonymous";
                this.backdropImg.onload = () => { this.backdropLoaded = true; };
                this.backdropImg.src = backdrop.href;
            }

            this.screenMat = new THREE.MeshBasicMaterial({ map: this.screenTex });
            this.screenMesh = new THREE.Mesh(screenGeo, this.screenMat);
            this.screenMesh.position.set(0, 4.45, -10.96);
            this.scene.add(this.screenMesh);
        }

        drawLiveScreenFrame(timeSec) {
            const ctx = this.screenCtx;
            const W = this.screenCanvas.width;
            const H = this.screenCanvas.height;

            ctx.fillStyle = "#060412";
            ctx.fillRect(0, 0, W, H);

            if (this.backdropLoaded) {
                const t = this.trailerPlaying ? timeSec : 0;
                const zoom = 1.06 + Math.sin(t * 0.45) * 0.06;
                const panX = Math.sin(t * 0.32) * 32;
                const panY = Math.cos(t * 0.25) * 14;
                const dw = W * zoom;
                const dh = H * zoom;
                ctx.drawImage(this.backdropImg, (W - dw) / 2 + panX, (H - dh) / 2 + panY, dw, dh);
            } else {
                const g = ctx.createLinearGradient(0, 0, W, H);
                g.addColorStop(0, "#1e1b4b");
                g.addColorStop(0.5, "#7c3aed");
                g.addColorStop(1, "#ec4899");
                ctx.fillStyle = g;
                ctx.fillRect(0, 0, W, H);
            }

            const vig = ctx.createRadialGradient(W / 2, H / 2, W * 0.26, W / 2, H / 2, W * 0.62);
            vig.addColorStop(0, "rgba(0,0,0,0)");
            vig.addColorStop(1, "rgba(4,2,14,0.48)");
            ctx.fillStyle = vig;
            ctx.fillRect(0, 0, W, H);

            ctx.fillStyle = "rgba(0,0,0,0.58)";
            ctx.fillRect(0, 0, W, 24);
            ctx.fillRect(0, H - 24, W, 24);

            if (this.trailerPlaying) {
                const pulse = 0.55 + Math.sin(timeSec * 4) * 0.45;
                ctx.fillStyle = `rgba(236, 72, 153, ${pulse.toFixed(2)})`;
                ctx.beginPath(); ctx.arc(36, 46, 6, 0, Math.PI * 2); ctx.fill();

                ctx.fillStyle = "rgba(255,255,255,0.94)";
                ctx.font = "700 18px 'Plus Jakarta Sans', sans-serif";
                ctx.fillText(`NOW PLAYING TRAILER · ${(this.movie.title || "").toUpperCase()}`, 52, 52);

                const pct = ((timeSec * 0.04) % 1);
                ctx.fillStyle = "rgba(255,255,255,0.2)";
                ctx.fillRect(28, H - 14, W - 56, 4);
                const barGrad = ctx.createLinearGradient(28, 0, W - 28, 0);
                barGrad.addColorStop(0, "#7c3aed");
                barGrad.addColorStop(0.5, "#ec4899");
                barGrad.addColorStop(1, "#38bdf8");
                ctx.fillStyle = barGrad;
                ctx.fillRect(28, H - 14, (W - 56) * pct, 4);
            } else {
                ctx.fillStyle = "rgba(255,255,255,0.88)";
                ctx.font = "700 20px 'Plus Jakarta Sans', sans-serif";
                ctx.fillText(`STORYLINE IMAX · ${(this.movie.title || "").toUpperCase()}`, 32, 52);
            }

            this.screenTex.needsUpdate = true;
        }

        // Seat codes come from the caller as-is ("A2" and "A02" are different codes), so the hall
        // never invents a code: position and type are always looked up in this layout.
        setLayout(seats, columnCount) {
            this.layout = new Map(seats.map(s => [s.code, s]));
            const labels = new Map();
            seats.forEach(s => { if (!labels.has(s.row)) labels.set(s.row, s.code.replace(/\d+$/, "")); });
            this.rows = [...labels.entries()].sort((a, b) => a[0] - b[0]).map(([row, label]) => ({ row, label }));
            this.rowIndex = new Map(this.rows.map((r, i) => [r.row, i]));
            this.columnCount = columnCount ||
                Math.max(...seats.map(s => s.column + (s.seatType === "Sweetbox" ? 1 : 0)));

            // Fit any room into the same hall: big rooms get tighter rows / smaller chairs.
            const steps = Math.max(1, this.rows.length - 1);
            this.rowStep = Math.min(2.05, 14.35 / steps);
            this.rowRise = Math.min(0.46, 3.22 / steps);
            this.colStep = Math.min(1, 14 / this.columnCount);
            this.seatScale = Math.min(1, this.colStep, this.rowStep);
        }

        getSeatCoords(code) {
            const seat = this.layout.get(code);
            const rowIdx = this.rowIndex.get(seat.row);
            const center = seat.column + (seat.seatType === "Sweetbox" ? 0.5 : 0);
            const aisle = Math.floor(this.columnCount / 2) + 0.5;
            return {
                x: (center - (this.columnCount + 1) / 2) * this.colStep + Math.sign(center - aisle) * 0.52,
                y: 0.25 + rowIdx * this.rowRise,
                z: -4.0 + rowIdx * this.rowStep
            };
        }

        getSeatMaterial(code, isHovered = false) {
            if (this.soldSeats.has(code)) return this.mats.sold;
            if (this.heldSeats.has(code)) return this.mats.held;
            if (this.pickedSeats.has(code)) return code === this.activeSeat ? this.mats.activePicked : this.mats.picked;
            if (isHovered) return this.mats.hover;
            if (this.accessibleSeats.has(code)) return this.mats.access;
            const type = this.layout.get(code)?.seatType;
            if (type === "Sweetbox") return this.mats.sweet;
            if (type === "VIP") return this.mats.vip;
            return this.mats.std;
        }

        buildSeats() {
            // Textured Plush Velvet & Leather PBR Materials
            this.mats = {
                std: new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#b91c47"), roughness: 0.62, metalness: 0.06 }),
                vip: new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#7c3aed"), roughness: 0.56, metalness: 0.12 }),
                sweet: new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#db2777"), roughness: 0.54, metalness: 0.12 }),
                access: new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#0284c7"), roughness: 0.56, metalness: 0.12 }),
                sold: new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#475569", 0.08), roughness: 0.78, metalness: 0.08 }),
                held: new THREE.MeshStandardMaterial({ map: makeVelvetTexture("#f59e0b"), roughness: 0.55, metalness: 0.1 }),
                picked: new THREE.MeshStandardMaterial({ color: 0x22d3ee, emissive: 0x0891b2, emissiveIntensity: 0.48, roughness: 0.4 }),
                activePicked: new THREE.MeshStandardMaterial({ color: 0x67e8f9, emissive: 0x22d3ee, emissiveIntensity: 0.78, roughness: 0.32 }),
                hover: new THREE.MeshStandardMaterial({ color: 0xc084fc, emissive: 0x9333ea, emissiveIntensity: 0.5, roughness: 0.4 }),
                arm: new THREE.MeshStandardMaterial({ color: 0x1a162b, roughness: 0.38, metalness: 0.32 }),
                frame: new THREE.MeshStandardMaterial({ color: 0x0e0b1a, roughness: 0.48, metalness: 0.6 }),
                trim: new THREE.MeshStandardMaterial({ color: 0xe9d5ff, roughness: 0.3, metalness: 0.72 }),
                cupRing: new THREE.MeshStandardMaterial({ color: 0xcbd5e1, roughness: 0.22, metalness: 0.9 })
            };

            const tierCarpetMat = new THREE.MeshStandardMaterial({ map: makeCarpetTexture(), roughness: 0.92 });
            const stepNoseMat = new THREE.MeshStandardMaterial({ color: 0x3b2f69, roughness: 0.45, metalness: 0.45 });
            const stepLedMat = new THREE.MeshBasicMaterial({ color: 0x38bdf8 });

            // Sculpted luxury recliner geometries
            const baseGeo = new THREE.BoxGeometry(0.54, 0.24, 0.44);
            const seatCoreGeo = new THREE.BoxGeometry(0.68, 0.18, 0.54);
            const seatFrontRollGeo = new THREE.CylinderGeometry(0.09, 0.09, 0.68, 12);
            seatFrontRollGeo.rotateZ(Math.PI / 2);

            const backCoreGeo = new THREE.BoxGeometry(0.62, 0.78, 0.16);
            const backBolsterGeo = new THREE.CylinderGeometry(0.088, 0.096, 0.76, 10);
            const headrestGeo = new THREE.CylinderGeometry(0.115, 0.115, 0.62, 12);
            headrestGeo.rotateZ(Math.PI / 2);
            const topTrimGeo = new THREE.BoxGeometry(0.56, 0.026, 0.045);

            const armBodyGeo = new THREE.BoxGeometry(0.11, 0.36, 0.56);
            const armPadGeo = new THREE.CylinderGeometry(0.062, 0.062, 0.54, 10);
            armPadGeo.rotateX(Math.PI / 2);
            const cupRingGeo = new THREE.TorusGeometry(0.044, 0.01, 8, 16);
            cupRingGeo.rotateX(Math.PI / 2);

            const sbBaseGeo = new THREE.BoxGeometry(1.52, 0.24, 0.5);
            const sbSeatGeo = new THREE.BoxGeometry(1.62, 0.22, 0.6);
            const sbFrontRollGeo = new THREE.CylinderGeometry(0.11, 0.11, 1.62, 12);
            sbFrontRollGeo.rotateZ(Math.PI / 2);
            const sbBackGeo = new THREE.BoxGeometry(1.58, 0.84, 0.2);
            const sbHeadGeo = new THREE.CylinderGeometry(0.125, 0.125, 1.56, 12);
            sbHeadGeo.rotateZ(Math.PI / 2);

            // Large rooms draw simplified chairs so the scene stays smooth
            const detailed = this.layout.size <= 220;
            const step = this.rowStep;

            this.rows.forEach(({ row, label }, rowIdx) => {
                const z = -4.0 + rowIdx * step;
                const y = 0.25 + rowIdx * this.rowRise;

                // Elevated stadium step riser with textured carpet & metallic step nose
                const riser = new THREE.Mesh(new THREE.BoxGeometry(20.0, y + 0.2, step + 0.01), tierCarpetMat);
                riser.position.set(0, (y - 0.2) / 2, z);
                riser.receiveShadow = true;
                this.scene.add(riser);

                const lip = new THREE.Mesh(new THREE.BoxGeometry(20.0, 0.045, 0.09), stepNoseMat);
                lip.position.set(0, y + 0.01, z - step * 0.49);
                this.scene.add(lip);

                // Glowing cyan aisle step LED strips
                [-0.48, 0.48, -8.85, 8.85].forEach(lx => {
                    const led = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.04, step * 0.92), stepLedMat);
                    led.position.set(lx, y + 0.022, z);
                    this.scene.add(led);
                });

                // Illuminated Row Letter Markers on both sides of the center aisle!
                const rowTex = makeLabelTexture(label, "#12092e", "#7dd3fc", 64, 64);
                const rowSignMat = new THREE.MeshBasicMaterial({ map: rowTex });
                [-0.36, 0.36].forEach(rx => {
                    const m = new THREE.Mesh(new THREE.PlaneGeometry(0.26, 0.26), rowSignMat);
                    m.rotation.x = -Math.PI / 2;
                    m.position.set(rx, y + 0.025, z - step * 0.32);
                    this.scene.add(m);
                });

                for (const seat of this.layout.values()) {
                    if (seat.row !== row) continue;
                    const code = seat.code;
                    const pos = this.getSeatCoords(code);
                    const g = new THREE.Group();
                    g.position.set(pos.x, pos.y, pos.z);
                    g.scale.setScalar(this.seatScale);

                    const mat = this.getSeatMaterial(code);
                    const parts = [];

                    if (!detailed) {
                        const pair = seat.seatType === "Sweetbox";
                        const cush = new THREE.Mesh(pair ? sbSeatGeo : seatCoreGeo, mat);
                        cush.position.set(0, 0.27, -0.04);
                        const back = new THREE.Mesh(pair ? sbBackGeo : backCoreGeo, mat);
                        back.position.set(0, 0.68, 0.24);
                        back.rotation.x = -0.15;
                        [cush, back].forEach(part => {
                            part.userData.seatCode = code;
                            g.add(part); parts.push(part);
                        });
                    } else if (seat.seatType === "Sweetbox") {
                        const base = new THREE.Mesh(sbBaseGeo, this.mats.frame);
                        base.position.set(0, 0.12, 0);
                        g.add(base);

                        const cush = new THREE.Mesh(sbSeatGeo, mat);
                        cush.position.set(0, 0.28, -0.05);
                        cush.castShadow = true; cush.receiveShadow = true;
                        cush.userData.seatCode = code;
                        g.add(cush); parts.push(cush);

                        const frontRoll = new THREE.Mesh(sbFrontRollGeo, mat);
                        frontRoll.position.set(0, 0.28, -0.35);
                        frontRoll.userData.seatCode = code;
                        g.add(frontRoll); parts.push(frontRoll);

                        const back = new THREE.Mesh(sbBackGeo, mat);
                        back.position.set(0, 0.68, 0.24);
                        back.rotation.x = -0.16;
                        back.castShadow = true; back.receiveShadow = true;
                        back.userData.seatCode = code;
                        g.add(back); parts.push(back);

                        const head = new THREE.Mesh(sbHeadGeo, mat);
                        head.position.set(0, 1.1, 0.3);
                        head.castShadow = true;
                        head.userData.seatCode = code;
                        g.add(head); parts.push(head);

                        [-0.86, 0.86].forEach(ax => {
                            const arm = new THREE.Mesh(armBodyGeo, this.mats.arm);
                            arm.position.set(ax, 0.38, -0.02);
                            g.add(arm);

                            const pad = new THREE.Mesh(armPadGeo, this.mats.arm);
                            pad.position.set(ax, 0.56, -0.02);
                            g.add(pad);

                            const cup = new THREE.Mesh(cupRingGeo, this.mats.cupRing);
                            cup.position.set(ax, 0.618, -0.22);
                            g.add(cup);
                        });
                    } else {
                        const base = new THREE.Mesh(baseGeo, this.mats.frame);
                        base.position.set(0, 0.12, 0.02);
                        g.add(base);

                        const cush = new THREE.Mesh(seatCoreGeo, mat);
                        cush.position.set(0, 0.27, -0.04);
                        cush.castShadow = true; cush.receiveShadow = true;
                        cush.userData.seatCode = code;
                        g.add(cush); parts.push(cush);

                        const frontRoll = new THREE.Mesh(seatFrontRollGeo, mat);
                        frontRoll.position.set(0, 0.27, -0.31);
                        frontRoll.userData.seatCode = code;
                        g.add(frontRoll); parts.push(frontRoll);

                        const backGroup = new THREE.Group();
                        backGroup.position.set(0, 0.66, 0.22);
                        backGroup.rotation.x = -0.15;

                        const backCore = new THREE.Mesh(backCoreGeo, mat);
                        backCore.castShadow = true; backCore.receiveShadow = true;
                        backCore.userData.seatCode = code;
                        backGroup.add(backCore); parts.push(backCore);

                        [-0.31, 0.31].forEach(bx => {
                            const bolster = new THREE.Mesh(backBolsterGeo, mat);
                            bolster.position.set(bx, 0, -0.02);
                            bolster.userData.seatCode = code;
                            backGroup.add(bolster); parts.push(bolster);
                        });

                        const head = new THREE.Mesh(headrestGeo, mat);
                        head.position.set(0, 0.43, -0.01);
                        head.castShadow = true;
                        head.userData.seatCode = code;
                        backGroup.add(head); parts.push(head);

                        const trim = new THREE.Mesh(topTrimGeo, this.mats.trim);
                        trim.position.set(0, 0.54, 0.03);
                        backGroup.add(trim);

                        g.add(backGroup);

                        [-0.41, 0.41].forEach((ax, idxA) => {
                            const arm = new THREE.Mesh(armBodyGeo, this.mats.arm);
                            arm.position.set(ax, 0.36, -0.02);
                            g.add(arm);

                            const pad = new THREE.Mesh(armPadGeo, this.mats.arm);
                            pad.position.set(ax, 0.54, -0.02);
                            g.add(pad);

                            if (idxA === 1) {
                                const cup = new THREE.Mesh(cupRingGeo, this.mats.cupRing);
                                cup.position.set(ax, 0.598, -0.22);
                                g.add(cup);
                            }
                        });
                    }

                    this.scene.add(g);
                    this.seatGroups.set(code, parts);
                    parts.forEach(m => this.seatMeshes.push(m));
                }
            });
        }

        syncPickedSeats(pickedArray, activeSeat = null) {
            this.pickedSeats = new Set(pickedArray || []);
            this.activeSeat = activeSeat;
            this.refreshAllSeatColors();
        }

        syncSeatStatus(soldSeats, heldSeats) {
            this.soldSeats = new Set(soldSeats || []);
            this.heldSeats = new Set(heldSeats || []);
            this.refreshAllSeatColors();
        }

        refreshAllSeatColors() {
            this.seatGroups.forEach((parts, code) => {
                const mat = this.getSeatMaterial(code, code === this.hoveredSeat);
                parts.forEach(p => { p.material = mat; });
            });
        }

        updateOverviewCameraTarget() {
            const x = this.orbitCenter.x + Math.sin(this.orbitAzimuth) * Math.cos(this.orbitPolar) * this.orbitDist;
            const y = this.orbitCenter.y + Math.sin(this.orbitPolar) * this.orbitDist;
            const z = this.orbitCenter.z + Math.cos(this.orbitAzimuth) * Math.cos(this.orbitPolar) * this.orbitDist;
            this.targetCamPos.set(x, Math.max(2.2, Math.min(9.4, y)), Math.max(-9.5, Math.min(14.8, z)));
            this.targetLookAt.copy(this.orbitCenter);
        }

        flyToOverview() {
            if (this.dimTimer) { clearTimeout(this.dimTimer); this.dimTimer = null; }
            this.mode = "overview";
            this.orbitAzimuth = 0;
            this.orbitPolar = 0.34;
            this.orbitDist = 17.0;
            this.updateOverviewCameraTarget();
            this.setLights(false);
            this.onModeChange("overview", this.activeSeat);
        }

        flyToSeat(code, autoDim = true) {
            if (!code || !this.layout.has(code)) return;
            if (this.dimTimer) { clearTimeout(this.dimTimer); this.dimTimer = null; }

            const wasOverview = this.mode === "overview";
            this.mode = "seat";
            this.activeSeat = code;
            this.refreshAllSeatColors();

            const pos = this.getSeatCoords(code);
            this.targetCamPos.set(pos.x, pos.y + 1.18 * this.seatScale, pos.z - 0.14 * this.seatScale);
            this.targetLookAt.set(0, 4.35, -10.96);
            this.targetFpvYaw = 0;
            this.targetFpvPitch = 0;

            if (wasOverview && autoDim) {
                this.setLights(false);
                this.dimTimer = setTimeout(() => {
                    if (this.mode === "seat") this.setLights(true);
                }, 1050);
            }
            this.onModeChange("seat", code);
        }

        setLights(dimmed) { this.targetLightLevel = dimmed ? 0.10 : 1.0; }
        isLightsDimmed() { return this.targetLightLevel < 0.5; }
        setTrailerPlaying(playing) { this.trailerPlaying = playing; }

        bindEvents() {
            const dom = this.renderer.domElement;
            dom.style.cursor = "grab";

            dom.addEventListener("pointerdown", (e) => {
                this.isDragging = true;
                this.dragMoved = false;
                this.lastPointer = { x: e.clientX, y: e.clientY };
                dom.style.cursor = "grabbing";
            });

            window.addEventListener("pointerup", () => {
                if (this.isDragging) {
                    this.isDragging = false;
                    dom.style.cursor = this.hoveredSeat ? "pointer" : "grab";
                }
            });

            dom.addEventListener("pointermove", (e) => {
                const rect = dom.getBoundingClientRect();
                this.pointer.x = ((e.clientX - rect.left) / rect.width) * 2 - 1;
                this.pointer.y = -((e.clientY - rect.top) / rect.height) * 2 + 1;

                if (this.isDragging) {
                    const dx = e.clientX - this.lastPointer.x;
                    const dy = e.clientY - this.lastPointer.y;
                    if (Math.abs(dx) > 6 || Math.abs(dy) > 6) this.dragMoved = true;
                    this.lastPointer = { x: e.clientX, y: e.clientY };

                    if (this.mode === "overview") {
                        this.orbitAzimuth -= dx * 0.006;
                        this.orbitPolar = Math.max(0.12, Math.min(1.15, this.orbitPolar + dy * 0.005));
                        this.updateOverviewCameraTarget();
                    } else {
                        this.targetFpvYaw += dx * 0.006;
                        this.targetFpvPitch = Math.max(-0.55, Math.min(0.68, this.targetFpvPitch + dy * 0.005));
                    }
                    return;
                }

                this.raycaster.setFromCamera(this.pointer, this.camera);
                const hits = this.raycaster.intersectObjects(this.seatMeshes, false);
                const hitCode = hits.length ? hits[0].object.userData.seatCode : null;
                if (hitCode !== this.hoveredSeat) {
                    this.hoveredSeat = hitCode;
                    this.refreshAllSeatColors();
                    dom.style.cursor = hitCode ? "pointer" : "grab";
                    this.onSeatHover(hitCode, e.clientX - rect.left, e.clientY - rect.top);
                } else if (hitCode) {
                    this.onSeatHover(hitCode, e.clientX - rect.left, e.clientY - rect.top);
                }
            });

            dom.addEventListener("click", () => {
                if (this.dragMoved) return;
                this.raycaster.setFromCamera(this.pointer, this.camera);
                const hits = this.raycaster.intersectObjects(this.seatMeshes, false);
                if (hits.length) {
                    const code = hits[0].object.userData.seatCode;
                    if (code) this.onSeatClick(code);
                }
            });

            dom.addEventListener("wheel", (e) => {
                if (this.mode !== "overview") return;
                e.preventDefault();
                this.orbitDist = Math.max(8.5, Math.min(23.5, this.orbitDist + e.deltaY * 0.012));
                this.updateOverviewCameraTarget();
            }, { passive: false });
        }

        resize() {
            if (this.isDisposed || !this.container) return;
            const w = this.container.clientWidth;
            const h = this.container.clientHeight;
            if (w > 0 && h > 0) {
                this.camera.aspect = w / h;
                this.camera.updateProjectionMatrix();
                this.renderer.setSize(w, h);
            }
        }

        animate() {
            if (this.isDisposed) return;
            requestAnimationFrame(() => this.animate());

            const now = performance.now() * 0.001;

            // Smooth 3D camera flight
            const speed = this.mode === "seat" ? 0.075 : 0.095;
            this.camPos.lerp(this.targetCamPos, speed);
            this.lookAtPos.lerp(this.targetLookAt, speed);
            this.camera.position.copy(this.camPos);

            if (this.mode === "seat") {
                this.fpvYaw += (this.targetFpvYaw - this.fpvYaw) * 0.11;
                this.fpvPitch += (this.targetFpvPitch - this.fpvPitch) * 0.11;

                const dir = this.lookAtPos.clone().sub(this.camPos);
                const dist = dir.length();
                const baseYaw = Math.atan2(dir.x, dir.z);
                const basePitch = Math.asin(Math.max(-0.99, Math.min(0.99, dir.y / dist)));

                const yAngle = baseYaw + this.fpvYaw;
                const pAngle = Math.max(-0.75, Math.min(0.8, basePitch + this.fpvPitch));
                const lookTarget = new THREE.Vector3(
                    this.camPos.x + Math.sin(yAngle) * Math.cos(pAngle) * dist,
                    this.camPos.y + Math.sin(pAngle) * dist,
                    this.camPos.z + Math.cos(yAngle) * Math.cos(pAngle) * dist
                );
                this.camera.lookAt(lookTarget);
            } else {
                this.camera.lookAt(this.lookAtPos);
            }

            // Dramatic, realistic House Lights transition: Bright Warm Pre-Show <-> Atmospheric Movie Dark
            this.lightLevel += (this.targetLightLevel - this.lightLevel) * 0.048;
            this.ambientLight.intensity = 0.22 + this.lightLevel * 0.92;
            this.hemiLight.intensity = 0.26 + this.lightLevel * 1.25;
            if (this.keyLight) this.keyLight.intensity = 0.16 + this.lightLevel * 1.85;
            this.ceilingLights.forEach(pl => { pl.intensity = this.lightLevel * 18.0; });
            this.lightCones.forEach(cm => { cm.opacity = this.lightLevel * 0.065; });

            const fixBright = Math.round(45 + this.lightLevel * 210);
            this.fixtureMat.color.setRGB(fixBright / 255, (fixBright * 0.95) / 255, (fixBright * 0.82) / 255);
            this.beamMat.opacity = 0.065 - this.lightLevel * 0.055; // Projector beam pops when lights dim!

            if (this.screenLight) {
                this.screenLight.intensity = 20.0 + Math.sin(now * 2.1) * 2.2 + Math.cos(now * 3.7) * 1.4;
            }
            this.drawLiveScreenFrame(now);

            this.renderer.render(this.scene, this.camera);
        }

        dispose() {
            this.isDisposed = true;
            if (this.dimTimer) clearTimeout(this.dimTimer);
            if (this.resizeObserver) this.resizeObserver.disconnect();
            if (this.renderer) this.renderer.dispose();
        }
    }

    window.Storyline3DHall = Storyline3DHall;
})();
