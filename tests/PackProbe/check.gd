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
    var portraits = {}
    var cards = []
    var catalog = JSON.parse_string(FileAccess.get_file_as_string("res://Minato/audio/voice.json"))
    if not catalog is Dictionary or catalog.Lines.size() != 97 or catalog.Cues.size() != 118:
        printerr("Bad voice table")
        quit(20)
        return
    var kills = catalog.Cues.get("kill", [])
    if kills.size() != 9 or not kills.has("finish_blade") or not kills.has("narrow") or not kills.has("finish_next"):
        printerr("Missing ultimate / victory lines in kill rotation")
        quit(20)
        return
    for key in ["S06:rasengan", "R04:hiraishin_two", "R09:beast", "R10:spiral_three",
            "U36:gale_two", "R17:bunta", "R21:chakra", "D07:hiraishin_two", "D08:beast"]:
        var pair = key.split(":")
        if not catalog.Cues.get(pair[0], []).has(pair[1]):
            printerr("Skill does not match " + key)
            quit(21)
            return
    var used_lines = {}
    for cue in catalog.Cues:
        if catalog.Cues[cue].is_empty():
            printerr("Empty cue " + cue)
            quit(21)
            return
        var seen = {}
        for line in catalog.Cues[cue]:
            if seen.has(line):
                printerr("Duplicate " + cue + " / " + line)
                quit(21)
                return
            seen[line] = true
            if not catalog.Lines.has(line):
                printerr("No such line " + line)
                quit(21)
                return
            used_lines[line] = true
    for line in catalog.Lines:
        var clip = load("res://Minato/audio/voice/" + line + ".wav")
        if not used_lines.has(line) or not clip is AudioStreamWAV or clip.get_length() < .18 or clip.get_length() > 4.0 or clip.loop_mode != AudioStreamWAV.LOOP_DISABLED:
            printerr("Invalid or unreachable voice " + line)
            quit(22)
            return
    print("Verified 97 playable non-looping WAV lines, 118 cues, 9 kill lines including victories")
    for lang in ["zhs", "eng"]:
        for table in ["cards", "characters", "ancients", "powers", "relics", "settings_ui"]:
            var path = "res://Minato/localization/" + lang + "/" + table + ".json"
            var content = JSON.parse_string(FileAccess.get_file_as_string(path))
            if not content is Dictionary:
                printerr("Localization broken: " + path)
                quit(11)
                return
            if table == "relics" and content.size() != 15:
                printerr("5 relics expected in " + lang)
                quit(23)
                return
            if table == "cards":
                for key in content.keys():
                    if key.begins_with("MINATO-TECHNIQUE_") and key.ends_with(".title"):
                        num += 1
                        var id = key.trim_prefix("MINATO-TECHNIQUE_").trim_suffix(".title")
                        if not catalog.Cues.has(id):
                            printerr("No cue for " + id)
                            quit(24)
                            return
                        if lang == "zhs": cards.append(id.to_lower())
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
    for id in cards:
        for prefix in ["", "big/"]:
            var tex = load("res://Minato/images/card_portraits/" + prefix + id + ".png")
            if not tex is Texture2D or tex.get_width() < (400 if prefix else 250) or absf(tex.get_height() - .76 * tex.get_width()) > 1:
                printerr("Broken portrait " + prefix + id)
                quit(25)
                return
            var digest = tex.get_image().get_data().hex_encode().sha256_text()
            if portraits.has(digest):
                printerr("Duplicate illustration " + id + " and " + portraits[digest])
                quit(26)
                return
            portraits[digest] = id
    print("Verified 106 unique large portraits and 106 hand textures")
    var icons = {}
    for category in ["powers", "relics"]:
        var names = ["u11","u12","u30","u31","u32","u33","u34","u35","r03","r05","r19","r20","r21","r22","r23","r24","r25","m05","a02","conduction","shadowdouble","pincer","flightcounter","flightmark","flankmark"] if category == "powers" else ["kunai","seal","knot","balloon","headband"]
        for part in names:
            for size in ["","big/"]:
                var pic = load("res://Minato/images/" + category + "/" + size + part + ".png")
                var px = 256 if size else (64 if category == "powers" else 94)
                if not pic is Texture2D or pic.get_size() != Vector2(px,px):
                    printerr("Missing or invalid icon " + part)
                    quit(27)
                    return
                var bytes = pic.get_image().get_data()
                var hash_key = bytes.hex_encode().sha256_text()
                if icons.has(hash_key):
                    printerr("Repeated icon " + part)
                    quit(28)
                    return
                icons[hash_key] = part
            if category == "relics" and not load("res://Minato/images/relics/" + part + "_outline.png") is Texture2D:
                printerr("Missing relic outline " + part)
                quit(29)
                return
    print("Verified 25 status icons and 5 relics, both sizes and relic outlines")
    for item in ["battle", "attack", "rest", "merchant", "cast", "chakra", "chakra_cast", "chakra_strike", "charui/big_energy", "charui/text_energy", "charui/marker", "charui/select", "charui/select_locked", "charui/portrait", "charui/portrait_outline"]:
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
            for key in ["%Visuals", "%Bounds", "%IntentPos", "%TalkPos", "%OrbPos", "%CenterPos", "%FormVfx", "ShadowDouble", "ShadowFlash", "Visuals/Idle", "Visuals/Thrust", "Visuals/Channel"]:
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
                if n.get_node("Visuals/Channel").visible != (key == "Cast") or (key == "Cast" and n.get_node("Visuals/Idle").visible):
                    printerr("Wrong cast frame " + key)
                    quit(30)
                    return
                anim.advance(1.0)
                if n.get_node("Visuals/Channel").visible:
                    printerr("Stale cast frame " + key)
                    quit(31)
                    return
            print("Battle anchors + animation triggers OK")
        if scene_name == "character_select":
            print("Select region size ",n.get_node("Illustration").texture.get_size())
        if scene_name in ["rest","merchant"]:
            var pose = n.get_node("%Visuals")
            if not pose.texture.resource_path.ends_with("/" + scene_name + ".png"):
                printerr("Wrong scene sprite " + scene_name)
                quit(32)
                return
            var img = pose.texture.get_image()
            if img.is_compressed(): img.decompress()
            var mask = BitMap.new()
            mask.create_from_image_alpha(img, .5)
            var last = 0
            var feet = [false,false]
            for y in range(int(img.get_height()*.92), img.get_height()):
                for x in range(img.get_width()):
                    if mask.get_bit(x,y):
                        last = y
                        feet[int(x >= img.get_width()*.5)] = true
            var floor_pos = pose.position.y + pose.scale.y * (last - img.get_height()*.5)
            if not (feet[0] and feet[1]) or absf(floor_pos) > 3.0:
                printerr("Grounding or foot visibility failed " + scene_name, " ", feet, " ", floor_pos)
                quit(33)
                return
            print(scene_name, " feet both visible, y=", floor_pos)
        if scene_name == "rest":
            if not n.get_node_or_null("%Hitbox") or not n.get_node_or_null("ControlRoot"):
                quit(5)
                return
        print(scene_name, " OK")
        root.remove_child(n)
        n.free()
    print("SCENES PASS")
    quit(0)
