'use client';

import { Crosshair, Headset, Keyboard, MousePointer2, Volume2 } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import * as THREE from 'three';

function makeLabel(text: string, color = '#54ddff', width = 768, height = 180) {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const context = canvas.getContext('2d');
  if (!context) return null;

  context.fillStyle = 'rgba(3, 10, 18, .92)';
  context.fillRect(0, 0, width, height);
  context.strokeStyle = color;
  context.lineWidth = 7;
  context.strokeRect(7, 7, width - 14, height - 14);
  context.font = '800 62px Arial';
  context.textAlign = 'center';
  context.textBaseline = 'middle';
  context.fillStyle = '#f4fbff';
  context.shadowColor = color;
  context.shadowBlur = 18;
  context.fillText(text, width / 2, height / 2 + 4);

  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 8;
  return texture;
}

function makeSign(text: string, color: string, width: number, height: number) {
  const texture = makeLabel(text, color);
  const material = new THREE.MeshBasicMaterial({ map: texture ?? undefined, transparent: true });
  return new THREE.Mesh(new THREE.PlaneGeometry(width, height), material);
}

function addBox(
  scene: THREE.Scene,
  name: string,
  position: [number, number, number],
  scale: [number, number, number],
  material: THREE.Material,
) {
  const mesh = new THREE.Mesh(new THREE.BoxGeometry(...scale), material);
  mesh.name = name;
  mesh.position.set(...position);
  mesh.castShadow = true;
  mesh.receiveShadow = true;
  scene.add(mesh);
  return mesh;
}

function addTrainingDummy(scene: THREE.Scene, x: number, z: number, accent: THREE.Material) {
  const mannequin = new THREE.MeshStandardMaterial({ color: 0x8393a5, roughness: 0.72, metalness: 0.08 });
  const table = new THREE.MeshStandardMaterial({ color: 0x172536, roughness: 0.5, metalness: 0.55 });

  addBox(scene, 'training table', [x, 0.72, z], [2.2, 0.18, 1.05], table);
  addBox(scene, 'table glow', [x, 0.59, z], [1.85, 0.04, 0.8], accent);

  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.34, 0.72, 8, 16), mannequin);
  torso.rotation.z = Math.PI / 2;
  torso.rotation.y = Math.PI / 2;
  torso.position.set(x, 0.98, z);
  torso.castShadow = true;
  scene.add(torso);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.25, 20, 16), mannequin);
  head.position.set(x, 1.0, z - 0.62);
  head.castShadow = true;
  scene.add(head);
}

function addBay(
  scene: THREE.Scene,
  x: number,
  z: number,
  title: string,
  color: number,
) {
  const frame = new THREE.MeshStandardMaterial({ color: 0x172434, roughness: 0.35, metalness: 0.75 });
  const accent = new THREE.MeshStandardMaterial({
    color,
    emissive: color,
    emissiveIntensity: 2.4,
    roughness: 0.35,
  });

  addBox(scene, `${title} left frame`, [x - 1.6, 1.65, z], [0.17, 3.3, 2.4], frame);
  addBox(scene, `${title} right frame`, [x + 1.6, 1.65, z], [0.17, 3.3, 2.4], frame);
  addBox(scene, `${title} header`, [x, 3.22, z], [3.35, 0.18, 2.4], frame);
  addBox(scene, `${title} glow left`, [x - 1.47, 1.7, z + 1.18], [0.045, 2.65, 0.04], accent);
  addBox(scene, `${title} glow right`, [x + 1.47, 1.7, z + 1.18], [0.045, 2.65, 0.04], accent);

  const sign = makeSign(title, `#${color.toString(16).padStart(6, '0')}`, 2.8, 0.64);
  sign.position.set(x, 2.78, z + 1.22);
  scene.add(sign);

  addTrainingDummy(scene, x, z + 0.05, accent);
}

function buildHub(scene: THREE.Scene) {
  scene.background = new THREE.Color(0x02070d);
  scene.fog = new THREE.FogExp2(0x02070d, 0.027);

  const floorMaterial = new THREE.MeshStandardMaterial({ color: 0x0a131e, roughness: 0.62, metalness: 0.42 });
  const wallMaterial = new THREE.MeshStandardMaterial({ color: 0x111d29, roughness: 0.55, metalness: 0.38 });
  const darkMetal = new THREE.MeshStandardMaterial({ color: 0x07101a, roughness: 0.35, metalness: 0.76 });
  const cyan = new THREE.MeshStandardMaterial({ color: 0x38cfff, emissive: 0x27b9e9, emissiveIntensity: 2.6 });
  const amber = new THREE.MeshStandardMaterial({ color: 0xff9f1c, emissive: 0xe97800, emissiveIntensity: 2.4 });

  addBox(scene, 'floor', [0, -0.12, -1], [18, 0.24, 21], floorMaterial);
  addBox(scene, 'left wall', [-9, 2.5, -1], [0.25, 5, 21], wallMaterial);
  addBox(scene, 'right wall', [9, 2.5, -1], [0.25, 5, 21], wallMaterial);
  addBox(scene, 'back wall', [0, 2.5, -11.5], [18, 5, 0.25], wallMaterial);
  addBox(scene, 'entry wall left', [-6.4, 2.5, 9.5], [5.2, 5, 0.25], wallMaterial);
  addBox(scene, 'entry wall right', [6.4, 2.5, 9.5], [5.2, 5, 0.25], wallMaterial);

  const grid = new THREE.GridHelper(18, 36, 0x1bb8e8, 0x163449);
  grid.position.y = 0.015;
  grid.position.z = -1;
  const gridMaterials = Array.isArray(grid.material) ? grid.material : [grid.material];
  gridMaterials.forEach((material) => {
    material.transparent = true;
    material.opacity = 0.24;
  });
  scene.add(grid);

  for (let z = 7; z >= -10; z -= 2.8) {
    addBox(scene, `ceiling beam ${z}`, [0, 4.75, z], [17.8, 0.15, 0.22], darkMetal);
    addBox(scene, `ceiling light ${z}`, [0, 4.64, z], [4.4, 0.035, 0.16], cyan);
  }

  addBay(scene, -5.3, -3.2, 'ANAPHYLAXIS', 0x47d7ff);
  addBay(scene, 0, -3.2, 'AIRWAY', 0xffa928);
  addBay(scene, 5.3, -3.2, 'HEMORRHAGE', 0xff4c4c);

  addBox(scene, 'certification doorway', [0, 1.85, -11.22], [5.2, 3.7, 0.24], darkMetal);
  addBox(scene, 'certification opening', [0, 1.65, -11.05], [3.8, 3.0, 0.16], new THREE.MeshBasicMaterial({ color: 0x061522 }));
  addBox(scene, 'door left glow', [-1.92, 1.75, -10.91], [0.06, 3.1, 0.07], cyan);
  addBox(scene, 'door right glow', [1.92, 1.75, -10.91], [0.06, 3.1, 0.07], cyan);
  const certification = makeSign('CERTIFICATION', '#55ddff', 3.7, 0.72);
  certification.position.set(0, 3.78, -10.94);
  scene.add(certification);

  const title = makeSign('FIRST // 180', '#55ddff', 5.6, 1.2);
  title.position.set(0, 3.92, 9.32);
  title.rotation.y = Math.PI;
  scene.add(title);

  const ambient = new THREE.HemisphereLight(0x8ddfff, 0x06101a, 1.65);
  scene.add(ambient);

  const key = new THREE.DirectionalLight(0xd5f4ff, 2.2);
  key.position.set(2, 8, 5);
  key.castShadow = REDACTED_FOR_TRANSFER
  scene.add(key);

  [-5.3, 0, 5.3].forEach((x, index) => {
    const light = new THREE.PointLight(index === 1 ? 0xffa928 : 0x41d9ff, 34, 7, 2);
    light.position.set(x, 3.3, -1.4);
    scene.add(light);
  });

  const doorwayLight = new THREE.PointLight(0x39d8ff, 45, 9, 2);
  doorwayLight.position.set(0, 2.5, -9.5);
  scene.add(doorwayLight);
}

export default function Home() {
  const mountRef = useRef<HTMLDivElement>(null);
  const positionRef = useRef<HTMLSpanElement>(null);
  const [hasEntered, setHasEntered] = useState(false);

  useEffect(() => {
    const mount = mountRef.current;
    if (!mount) return;

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(72, mount.clientWidth / mount.clientHeight, 0.05, 100);
    camera.position.set(0, 1.65, 7.7);
    camera.lookAt(0, 1.6, -3);

    const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.setSize(mount.clientWidth, mount.clientHeight);
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.1;
    renderer.domElement.setAttribute('aria-label', 'Walkable 3D first-aid training hub');
    renderer.domElement.tabIndex = 0;
    mount.appendChild(renderer.domElement);

    buildHub(scene);

    camera.rotation.order = 'YXZ';
    let isDragging = false;
    let yaw = 0;
    let pitch = 0;
    const onPointerDown = (event: PointerEvent) => {
      if (event.button !== 0) return;
      isDragging = true;
      renderer.domElement.focus();
      renderer.domElement.setPointerCapture(event.pointerId);
    };
    const onPointerMove = (event: PointerEvent) => {
      if (!isDragging) return;
      yaw -= event.movementX * 0.0026;
      pitch = THREE.MathUtils.clamp(pitch - event.movementY * 0.0026, -1.2, 1.2);
      camera.rotation.set(pitch, yaw, 0);
    };
    const onPointerUp = (event: PointerEvent) => {
      isDragging = false;
      if (renderer.domElement.hasPointerCapture(event.pointerId)) {
        renderer.domElement.releasePointerCapture(event.pointerId);
      }
    };
    renderer.domElement.addEventListener('pointerdown', onPointerDown);
    renderer.domElement.addEventListener('pointermove', onPointerMove);
    renderer.domElement.addEventListener('pointerup', onPointerUp);
    renderer.domElement.addEventListener('pointercancel', onPointerUp);

    const keys = new Set<string>();
    const movementKeys = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'KeyW', 'KeyA', 'KeyS', 'KeyD']);
    const onKeyDown = (event: KeyboardEvent) => {
      if (movementKeys.has(event.code)) event.preventDefault();
      keys.add(event.code);

      if (movementKeys.has(event.code) && !event.repeat) {
        const tapForward = new THREE.Vector3();
        const tapRight = new THREE.Vector3();
        const tapMovement = new THREE.Vector3();
        camera.getWorldDirection(tapForward);
        tapForward.y = 0;
        tapForward.normalize();
        tapRight.crossVectors(tapForward, camera.up).normalize();

        if (event.code === 'ArrowUp' || event.code === 'KeyW') tapMovement.add(tapForward);
        if (event.code === 'ArrowDown' || event.code === 'KeyS') tapMovement.sub(tapForward);
        if (event.code === 'ArrowRight' || event.code === 'KeyD') tapMovement.add(tapRight);
        if (event.code === 'ArrowLeft' || event.code === 'KeyA') tapMovement.sub(tapRight);

        camera.position.add(tapMovement.multiplyScalar(0.18));
        camera.position.x = THREE.MathUtils.clamp(camera.position.x, -8.35, 8.35);
        camera.position.z = THREE.MathUtils.clamp(camera.position.z, -10.15, 8.85);
      }
    };
    const onKeyUp = (event: KeyboardEvent) => keys.delete(event.code);
    window.addEventListener('keydown', onKeyDown);
    window.addEventListener('keyup', onKeyUp);

    const onResize = () => {
      camera.aspect = mount.clientWidth / mount.clientHeight;
      camera.updateProjectionMatrix();
      renderer.setSize(mount.clientWidth, mount.clientHeight);
    };
    window.addEventListener('resize', onResize);

    const clock = new THREE.Clock();
    let animationFrame = 0;
    const forward = new THREE.Vector3();
    const right = new THREE.Vector3();
    const movement = new THREE.Vector3();

    const animate = () => {
      animationFrame = requestAnimationFrame(animate);
      const delta = Math.min(clock.getDelta(), 0.05);
      const speed = (keys.has('ShiftLeft') || keys.has('ShiftRight')) ? 6.2 : 3.6;

      camera.getWorldDirection(forward);
      forward.y = 0;
      forward.normalize();
      right.crossVectors(forward, camera.up).normalize();
      movement.set(0, 0, 0);

      if (keys.has('ArrowUp') || keys.has('KeyW')) movement.add(forward);
      if (keys.has('ArrowDown') || keys.has('KeyS')) movement.sub(forward);
      if (keys.has('ArrowRight') || keys.has('KeyD')) movement.add(right);
      if (keys.has('ArrowLeft') || keys.has('KeyA')) movement.sub(right);

      if (movement.lengthSq() > 0) {
        movement.normalize().multiplyScalar(speed * delta);
        camera.position.add(movement);
        camera.position.x = THREE.MathUtils.clamp(camera.position.x, -8.35, 8.35);
        camera.position.z = THREE.MathUtils.clamp(camera.position.z, -10.15, 8.85);
        camera.position.y = 1.65;
      }

      if (positionRef.current) {
        positionRef.current.textContent = `X ${camera.position.x.toFixed(1)} · Z ${camera.position.z.toFixed(1)}`;
      }

      renderer.render(scene, camera);
    };
    animate();

    return () => {
      cancelAnimationFrame(animationFrame);
      window.removeEventListener('keydown', onKeyDown);
      window.removeEventListener('keyup', onKeyUp);
      window.removeEventListener('resize', onResize);
      renderer.domElement.removeEventListener('pointerdown', onPointerDown);
      renderer.domElement.removeEventListener('pointermove', onPointerMove);
      renderer.domElement.removeEventListener('pointerup', onPointerUp);
      renderer.domElement.removeEventListener('pointercancel', onPointerUp);
      renderer.dispose();
      scene.traverse((object) => {
        if (object instanceof THREE.Mesh) {
          object.geometry.dispose();
          const materials = Array.isArray(object.material) ? object.material : [object.material];
          materials.forEach((material) => {
            if ('map' in material && material.map instanceof THREE.Texture) material.map.dispose();
            material.dispose();
          });
        }
      });
      mount.removeChild(renderer.domElement);
    };
  }, []);

  return (
    <main className="relative h-screen overflow-hidden bg-[#02070d] text-white">
      <div ref={mountRef} className="absolute inset-0 cursor-grab active:cursor-grabbing" />

      <header className="pointer-events-none absolute inset-x-0 top-0 z-10 flex items-center justify-between bg-gradient-to-b from-black/80 to-transparent px-6 py-5 md:px-9">
        <div className="flex items-center gap-3">
          <span className="grid size-10 place-items-center rounded-xl border border-cyan-300/30 bg-cyan-300/10 shadow-[0_0_28px_rgba(65,217,255,.2)]">
            <Headset className="size-5 text-cyan-300" />
          </span>
          <div>
            <p className="text-lg font-black tracking-[-0.04em]">FIRST<span className="text-cyan-300">//</span>180</p>
            <p className="text-[9px] font-bold uppercase tracking-[.24em] text-white/45">Training hub prototype</p>
          </div>
        </div>
        <div className="hidden items-center gap-2 rounded-full border border-white/10 bg-black/30 px-3 py-2 text-[10px] font-semibold uppercase tracking-[.18em] text-white/50 backdrop-blur-md sm:flex">
          <span className="size-1.5 animate-pulse rounded-full bg-emerald-400" />
          Real-time 3D
        </div>
      </header>

      <div className="pointer-events-none absolute left-1/2 top-1/2 z-10 -translate-x-1/2 -translate-y-1/2">
        <Crosshair className="size-5 text-cyan-200/65 drop-shadow-[0_0_8px_#45d9ff]" strokeWidth={1.4} />
      </div>

      {!hasEntered && (
        <div className="absolute inset-0 z-20 grid place-items-center bg-black/35 px-5 backdrop-blur-[2px]">
          <button
            onClick={() => {
              setHasEntered(true);
              requestAnimationFrame(() => mountRef.current?.querySelector('canvas')?.focus());
            }}
            className="group w-full max-w-md rounded-3xl border border-cyan-300/25 bg-[#07111c]/90 p-7 text-left shadow-[0_30px_100px_rgba(0,0,0,.65),0_0_50px_rgba(65,217,255,.12)] transition hover:border-cyan-300/55 hover:bg-[#091724]"
          >
            <span className="mb-5 grid size-12 place-items-center rounded-2xl bg-cyan-300 text-[#061019] transition group-hover:scale-105">
              <MousePointer2 className="size-5" />
            </span>
            <span className="block text-3xl font-black tracking-[-.04em]">Enter the training hub</span>
            <span className="mt-2 block text-sm leading-6 text-white/55">
              Enter the room, then walk with the keyboard. Hold the left mouse button and drag to look around.
            </span>
            <span className="mt-6 flex items-center gap-4 border-t border-white/10 pt-5 text-xs font-semibold text-white/65">
              <span className="flex items-center gap-2"><Keyboard className="size-4 text-cyan-300" /> Arrow keys / WASD</span>
              <span className="flex items-center gap-2"><MousePointer2 className="size-4 text-cyan-300" /> Drag to look</span>
            </span>
          </button>
        </div>
      )}

      <div className="pointer-events-none absolute inset-x-0 bottom-0 z-10 flex items-end justify-between bg-gradient-to-t from-black/85 to-transparent px-6 pb-5 pt-20 md:px-9">
        <div className="flex items-center gap-3 rounded-2xl border border-white/10 bg-black/35 px-4 py-3 text-xs text-white/60 backdrop-blur-md">
          <Keyboard className="size-4 text-cyan-300" />
          <span><strong className="text-white">Move</strong> · arrows / WASD</span>
          <span className="text-white/20">|</span>
          <span><strong className="text-white">Sprint</strong> · Shift</span>
          <span className="text-white/20">|</span>
          <span ref={positionRef} data-testid="camera-position">X 0.0 · Z 7.7</span>
        </div>
        <div className="hidden items-center gap-2 text-[10px] font-semibold uppercase tracking-[.2em] text-white/35 sm:flex">
          <Volume2 className="size-4" /> Spatial audio ready
        </div>
      </div>
    </main>
  );
}
