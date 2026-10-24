"""Toto's animation cycles, keyed by code onto the rig from toto_build.py.

    Idle  2.0 s loop   breathing, looks around, slow tail sway
    Walk  0.67 s loop  lateral-sequence walk (LH, LF, RH, RF), in place, ~0.75 m per cycle
    Run   0.4 s loop   bouncy trot (diagonal pairs), in place, ~1 m per cycle
    Sit   2.0 s loop   sitting pose with breathing and a lazy tail sweep
    Wag   0.8 s loop   happy: fast tail wag, rump wiggle, head up, little bounce

All motions are written as rotations about armature-space axes (side = +X, forward = -Y, up = +Z) at
each bone's head, relative to its parent, then converted to the bone's local rotation. Loops end on
their first pose. No root motion: the NavMeshAgent moves Toto and the Animator only animates in place.
"""
import math

import bpy
from mathutils import Matrix, Quaternion, Vector

FPS = 30
TAU = 2 * math.pi
SIDE, FORWARD, UP = Vector((1, 0, 0)), Vector((0, -1, 0)), Vector((0, 0, 1))
SIDES = (("L", 1), ("R", -1))


def R(axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 3, axis)


def pitch(deg):
    """Positive tips the bone's far end down (nose down, or a leg's foot swinging back)."""
    return R(SIDE, deg)


def yaw(deg):
    """Positive turns toward the dog's left (+X)."""
    return R(UP, deg)


def roll(deg):
    """Positive rolls about the forward axis, lifting the dog's left side."""
    return R(FORWARD, deg)


def swing(deg):
    """A leg swinging forward by `deg` (feet point down, so forward is a negative pitch)."""
    return pitch(-deg)


def wave(t, cycles=1.0, phase=0.0):
    return math.sin(TAU * (t * cycles + phase))


def lift(t, phase):
    """0..1 during the swing half of a leg's cycle (foot off the ground), 0 while planted."""
    return max(0.0, math.sin(TAU * (t + phase)))


# ---------------------------------------------------------------- poses: t in [0, 1) -> {bone: (rot, offset)}

def idle(t):
    look = 12 * math.sin(TAU * t) * math.sin(TAU * t * 0.5 + 0.6)
    breath = wave(t, 2)
    pose = {
        "chest": (pitch(-1.2 * breath), None),
        "neck": (pitch(2 * wave(t, 1, 0.15)), None),
        "head": (yaw(look) @ pitch(3 * wave(t, 1, 0.3)), None),
        "hips": (Matrix.Identity(3), UP * (0.002 * breath)),
    }
    for i in range(1, 5):
        pose[f"tail.{i}"] = (yaw(8 * wave(t, 1, -0.08 * i)), None)
    for tag, s in SIDES:
        pose[f"ear.{tag}"] = (roll(-s * (3 + 2 * wave(t, 2, 0.2))), None)
    return pose


def gait(t, phases, swing_deg, bend_deg, bob, ear_flop, tail_deg, head_bob):
    """Shared leg cycle for walk and run. `phases` maps leg -> phase offset in cycles."""
    pose = {}
    for leg, phase in phases.items():
        tag = leg[-1]
        front = leg.startswith("F")
        a = swing_deg * math.sin(TAU * (t + phase))
        # The swing half lifts the foot: a leg moving forward is the derivative's sign, i.e. cos.
        up = max(0.0, math.cos(TAU * (t + phase)))
        if front:
            pose[f"upperarm.{tag}"] = (swing(a), None)
            pose[f"forearm.{tag}"] = (pitch(bend_deg * up), None)
            pose[f"frontpaw.{tag}"] = (pitch(-0.6 * bend_deg * up), None)
        else:
            pose[f"thigh.{tag}"] = (swing(a), None)
            pose[f"shin.{tag}"] = (pitch(bend_deg * up), None)
            pose[f"hindfoot.{tag}"] = (pitch(-0.8 * bend_deg * up), None)
            pose[f"hindpaw.{tag}"] = (pitch(-0.3 * bend_deg * up), None)
    pose["hips"] = (roll(1.5 * wave(t, 1)), UP * (bob * math.cos(TAU * 2 * t)))
    pose["chest"] = (roll(-1.5 * wave(t, 1)), None)
    pose["head"] = (pitch(head_bob * math.cos(TAU * (2 * t - 0.1))), None)
    for i in range(1, 5):
        pose[f"tail.{i}"] = (yaw(tail_deg * wave(t, 1, -0.1 * i)) @ pitch(-4), None)
    for tag, s in SIDES:
        # Ears lag the bounce: they lift as the head drops.
        pose[f"ear.{tag}"] = (roll(-s * (4 + ear_flop * math.cos(TAU * (2 * t - 0.25)))) @ pitch(ear_flop * 0.5), None)
    return pose


def walk(t):
    return gait(t, {"HL": 0.0, "FL": 0.25, "HR": 0.5, "FR": 0.75}, swing_deg=22, bend_deg=40, bob=0.006,
                ear_flop=6, tail_deg=10, head_bob=2.5)


def run(t):
    pose = gait(t, {"FL": 0.0, "HR": 0.0, "FR": 0.5, "HL": 0.5}, swing_deg=34, bend_deg=65, bob=0.018,
                ear_flop=16, tail_deg=6, head_bob=4)
    # Leaning into it: head forward and low, ears streaming back.
    pose["neck"] = (pitch(10), None)
    return pose


SIT_PITCH = 26          # how far the body tips nose-up when sitting
SIT_DROP = 0.108        # how far the hips sink


def sit(t):
    breath = wave(t, 2)
    pose = {
        "hips": (pitch(-SIT_PITCH), -UP * SIT_DROP + UP * 0.0015 * breath),
        "chest": (pitch(-1 * breath), None),
        "neck": (pitch(SIT_PITCH * 0.55), None),
        "head": (pitch(SIT_PITCH * 0.35) @ yaw(6 * math.sin(TAU * t)), None),
    }
    for tag, s in SIDES:
        # Front legs straight down again; back legs folded under, paws flat.
        pose[f"upperarm.{tag}"] = (pitch(SIT_PITCH), None)
        pose[f"frontpaw.{tag}"] = (pitch(-4), None)
        pose[f"thigh.{tag}"] = (swing(70) @ roll(-s * 8), None)
        pose[f"shin.{tag}"] = (pitch(100), None)
        pose[f"hindfoot.{tag}"] = (pitch(-70), None)
        pose[f"hindpaw.{tag}"] = (pitch(-30), None)
        pose[f"ear.{tag}"] = (roll(-s * 3), None)
    for i in range(1, 5):
        # The tail lies on the ground behind, sweeping lazily.
        pose[f"tail.{i}"] = (yaw(10 * wave(t, 1, -0.1 * i)) @ pitch(18 if i == 1 else 8), None)
    return pose


def wag(t):
    beat = wave(t, 3)
    pose = {
        "hips": (yaw(-4 * beat), UP * (0.004 * abs(wave(t, 3)))),
        "chest": (yaw(2 * beat), None),
        "neck": (pitch(-8), None),
        "head": (pitch(-6) @ roll(5 * math.sin(TAU * t)), None),
    }
    for i in range(1, 5):
        pose[f"tail.{i}"] = (yaw(34 * wave(t, 3, -0.06 * i)) @ pitch(-8), None)
    for tag, s in SIDES:
        pose[f"ear.{tag}"] = (roll(-s * (8 + 4 * wave(t, 3, 0.25))) @ pitch(6), None)
        pose[f"upperarm.{tag}"] = (swing(4 * max(0.0, wave(t, 3, 0 if s > 0 else 0.5))), None)
    return pose


CLIPS = [("Idle", 2.0, idle), ("Walk", 0.667, walk), ("Run", 0.4, run), ("Sit", 2.0, sit), ("Wag", 0.8, wag)]


# ---------------------------------------------------------------- keying

def key_clip(rig, name, seconds, pose_fn):
    action = bpy.data.actions.get(name)
    if action is not None:
        bpy.data.actions.remove(action)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = action
    frames = max(2, round(seconds * FPS))
    rest = {b.name: b.matrix_local.to_3x3() for b in rig.data.bones}
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    for f in range(frames + 1):
        pose = pose_fn((f % frames) / frames)
        for pb in rig.pose.bones:
            if pb.name == "root":
                continue
            rot, offset = pose.get(pb.name, (Matrix.Identity(3), None))
            b = rest[pb.name]
            pb.rotation_quaternion = (b.inverted() @ rot @ b).to_quaternion()
            pb.location = (b.inverted() @ offset) if offset is not None else Vector()
            pb.keyframe_insert("rotation_quaternion", frame=f, group=pb.name)
            if pb.name == "hips":
                pb.keyframe_insert("location", frame=f, group=pb.name)
    action.frame_range = (0, frames)
    return action


def animate(rig):
    bpy.context.scene.render.fps = FPS
    actions = [key_clip(rig, name, seconds, fn) for name, seconds, fn in CLIPS]
    # Each clip on its own NLA track, so the FBX exporter writes one take per clip.
    rig.animation_data.action = None
    for track in list(rig.animation_data.nla_tracks):
        rig.animation_data.nla_tracks.remove(track)
    for action in actions:
        track = rig.animation_data.nla_tracks.new()
        track.name = action.name
        strip = track.strips.new(action.name, 0, action)
        track.mute = True
    for pb in rig.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    return actions


def preview(rig, name):
    """Plays one clip in the viewport: assigns it and sets the scene range to it."""
    action = bpy.data.actions[name]
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = int(action.frame_range[0]), int(action.frame_range[1]) - 1
    scene.frame_set(scene.frame_start)
