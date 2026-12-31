extends SceneTree

func _initialize():
    call_deferred("check")

func check():
    var pack = OS.get_cmdline_user_args()[0]
    if not ProjectSettings.load_resource_pack(pack, true):
        printerr("Could not load " + pack)
        quit(10)
        return
    var num = 0
    for lang in ["zhs", "eng"]:
        for table in ["cards", "characters", "ancients", "powers", "relics"]:
            var path = "res://Minato/localization/" + lang + "/" + table + ".json"
            var content = JSON.parse_string(FileAccess.get_file_as_string(path))
            if not content is Dictionary:
                printerr("Localization broken: " + path)
                quit(11)
                return
            if table == "cards":
                for key in content.keys():
                    if key.begins_with("MINATO-TECHNIQUE_") and key.ends_with(".title"):
                        num += 1
                        for suffix in [".normal", ".enhanced", ".description"]:
                            if not content.has(key.trim_suffix(".title") + suffix):
                                printerr("Missing text " + key)
                                quit(12)
                                return
    if num != 212:
        printerr("Card count " + str(num))
        quit(13)
        return
    print("Verified 106 cards in both locale tables")
    for item in ["battle", "attack", "relics/kunai", "relics/kunai_outline", "relics/big/kunai", "charui/big_energy", "charui/text_energy", "charui/marker", "charui/select", "charui/select_locked", "charui/portrait", "charui/portrait_outline", "powers/mark", "powers/shadow", "powers/thread", "powers/power", "powers/big/mark", "powers/big/shadow", "powers/big/thread", "powers/big/power", "card_portraits/attack", "card_portraits/power", "card_portraits/skill", "card_portraits/big/attack", "card_portraits/big/power", "card_portraits/big/skill"]:
        var tex = load("res://Minato/images/" + item + ".png")
        if not tex is Texture2D or tex.get_width() <= 0:
            printerr("Missing texture " + item)
            quit(14)
            return
        if item == "battle" and tex.get_width() != 1039:
            printerr("Unexpected idle stance")
            quit(15)
            return
    print("Verified installed textures and revised standing pose")
    for scene_name in ["battle", "rest", "merchant", "character_select"]:
        var scene = load("res://Minato/scenes/" + scene_name + ".tscn")
        if not scene:
            quit(1)
            return
        var n = scene.instantiate()
        root.add_child(n)
        if scene_name == "battle":
            for key in ["%Visuals", "%Bounds", "%IntentPos", "%TalkPos", "%OrbPos", "%CenterPos", "%FormVfx", "ShadowDouble", "ShadowFlash", "Visuals/Idle", "Visuals/Thrust"]:
                if not n.get_node_or_null(key):
                    printerr("No " + key)
                    quit(2)
                    return
            var anim = n.get_node("AnimationPlayer")
            for key in ["Idle", "Attack", "Hit", "Cast", "Dead", "Revive"]:
                if not anim.has_animation(key):
                    quit(3)
                    return
                anim.play(key)
                anim.advance(.15)
                if key == "Attack" and (n.get_node("Visuals/Idle").visible or not n.get_node("Visuals/Thrust").visible):
                    quit(4)
                    return
                anim.advance(1.0)
            print("Battle anchors + animation triggers OK")
        if scene_name == "character_select":
            print("Select region size ",n.get_node("Illustration").texture.get_size())
        if scene_name == "rest":
            if not n.get_node_or_null("%Hitbox") or not n.get_node_or_null("ControlRoot"):
                quit(5)
                return
        print(scene_name, " OK")
        root.remove_child(n)
        n.free()
    print("SCENES PASS")
    quit(0)
