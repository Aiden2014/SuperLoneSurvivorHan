import csv
import re

INPUT_FILE = 'resources/teleplay_final.csv'
OUTPUT_VERBS = 'resources/extracted_verbs.csv'
OUTPUT_NOUNS = 'resources/extracted_nouns.csv'
STRINGS_ITEM_FILE = 'resources/strings-item.csv'

KNOWN_VERBS = {
    "Look at", "Use", "Talk to", "Pick up", "Open", "Close", 
    "Eat", "Drink", "Combine", "Give", "Bake", "Cook", "Brew", 
    "Swallow", "Read", "Swap", "Turn on", "Turn off", "Cut", "Roll", "Grill"
}

SCRIPT_KEYWORDS = {
    "wait", "state", "istate", "if", "mappage", "mapevent", "sound", 
    "music", "ambient", "global", "let", "alpha", "zbuffer", "anim",
    "face", "move", "goto", "break", "function", "trigger", "createhere",
    "priority", "hitbox", "interact", "rem", "print", "stopambience",
    "add", "decrease", "random", "check", "set", "load", "save"
}

COMMON_VERBS = {
    "be", "have", "do", "say", "get", "make", "go", "know", "take", "see", "come", "think",
    "look", "want", "give", "use", "find", "tell", "ask", "work", "seem", "feel", "try", "leave",
    "call", "keep", "let", "begin", "help", "show", "hear", "play", "run", "move", "like", "live",
    "believe", "hold", "bring", "happen", "write", "sit", "stand", "lose", "pay", "meet", "include",
    "continue", "set", "learn", "change", "lead", "understand", "watch", "follow", "stop", "create",
    "speak", "read", "allow", "add", "spend", "grow", "open", "walk", "win", "offer", "remember",
    "love", "consider", "appear", "buy", "wait", "serve", "die", "send", "expect", "build", "stay",
    "fall", "cut", "reach", "kill", "remain", "suggest", "raise", "pass", "sell", "require", "report",
    "decide", "pull", "break", "pick", "wear", "guess", "eat", "fill", "need", "drop", "plan",
    "draw", "hear", "receive", "agree", "paint", "prepare", "happen", "produce", "carry", "caught",
    "push", "state", "return", "believe", "remove", "explain", "hope", "develop", "feel", "break",
    "throw", "describe", "hit", "grow", "lay", "cover", "contain", "hang", "ride", "rest"
}

existing_items = set()
try:
    with open(STRINGS_ITEM_FILE, 'r', encoding='utf-8', errors='ignore') as f:
        reader = csv.reader(f)
        for row in reader:
            if len(row) >= 2:
                existing_items.add(row[1].strip().lower())
except FileNotFoundError:
    print(f"警告: 未找到 {STRINGS_ITEM_FILE}，将跳过已存在物品检查")

LOCATION_WORDS = {
    "hallway", "bedroom", "bathroom", "kitchen", "living room", "livingroom", 
    "entrance", "alley", "street", "tunnel", "passage", "cell", "room", 
    "yard", "exit", "balcony", "door", "building", "alleyway", "lobby",
    "corridor", "stairwell", "basement", "attic", "closet", "garage"
}

ITEM_KEYWORDS = {
    "key", "card", "note", "map", "ammo", "gun", "weapon", "pill", "medicine",
    "food", "drink", "bottle", "can", "tin", "box", "bag", "comic", "book",
    "tape", "cassette", "flare", "battery", "flashlight", "scissors", "tool"
}

def is_location_name(text):
    words = text.lower().split()
    
    for word in words:
        if word in ITEM_KEYWORDS:
            return False
    if len(words) == 2:
        if words[0].replace('-', '').isdigit() or re.match(r'\d+[a-z]*', words[0]):
            if words[1] in LOCATION_WORDS:
                return True
    
    if len(words) == 3:
        if words[0].replace('-', '').isdigit() or re.match(r'\d+[a-z]*', words[0]):
            if words[1] in LOCATION_WORDS or words[2] in LOCATION_WORDS:
                if ' '.join(words[1:]) in LOCATION_WORDS or words[1] + words[2] in LOCATION_WORDS:
                    return True
    
    if len(words) <= 3:
        for word in words:
            if word in {"street", "alley", "tunnel", "avenue", "entrance", "exit", "passage"}:
                return True
    
    return False

def is_valid_noun_phrase(text):
    """check if the text is a valid noun phrase based on several rules"""
    if text.lower().startswith("say "):
        return False
    if text.startswith("@"):
        return False
    if re.search(r'[^a-zA-Z0-9\s\-\'.,!?]', text):
        return False
    words = text.split()
    if len(words) > 5:
        return False
    if text.lower() in existing_items:
        return False
    if is_location_name(text):
        return False
    if re.search(r'[a-zA-Z]+\d+$', text.strip()):
        return False
    verbs_as_nouns = {"break", "cut", "hit", "roll", "drink", "bite", "shot", "drop", "turn", "run", "walk"}
    
    for word in words:
        word_lower = word.lower().strip(".,!?'-")
        if word_lower in COMMON_VERBS and word_lower not in verbs_as_nouns:
            return False
    
    return True

nouns = set()
dialogues = set()
potential_verbs = set()

def clean_string(s):
    return s.strip().replace('{CR}', '').replace('{LF}', '')

with open(INPUT_FILE, 'r', encoding='utf-8', errors='ignore') as f:
    reader = csv.reader(f)
    for row in reader:
        if len(row) < 5: continue
        
        content = row[4]
        dialogue_matches = re.findall(r'\[(.*?)\]', content)
        for d in dialogue_matches:
            clean_d = clean_string(d)
            dialogues.add(clean_d)
            color_matches = re.findall(r'\{[A-Z]+\}(.*?)\{[A-Z]+\}', clean_d)
            for c in color_matches:
                nouns.add(c.strip())

        script_noun_matches = re.findall(r'(?:pickup|drop|ifcarrying|ifnotcarrying)\s+([^:,]+)', content, re.IGNORECASE)
        for n in script_noun_matches:
            if n.lower() not in SCRIPT_KEYWORDS and len(n) > 2:
                nouns.add(clean_string(n))

        if ':' not in content:
            clean_content = clean_string(content)
            if len(clean_content) < 2: continue
            
            if clean_content in KNOWN_VERBS:
                potential_verbs.add(clean_content)
            elif clean_content.split(' ')[0].lower() not in SCRIPT_KEYWORDS:
                if not re.search(r'[=\(\)<>]', clean_content):
                    nouns.add(clean_content)

with open(OUTPUT_VERBS, 'w', encoding='utf-8', newline='') as f:
    writer = csv.writer(f)
    for v in sorted(list(KNOWN_VERBS)):
        writer.writerow([v, v])

with open(OUTPUT_NOUNS, 'w', encoding='utf-8', newline='') as f:
    writer = csv.writer(f)
    filtered_nouns = [n for n in nouns if n not in KNOWN_VERBS and len(n) > 1 and is_valid_noun_phrase(n)]
    for n in sorted(filtered_nouns):
        writer.writerow([n, n])

print(f"finished extracting verbs and nouns!")
print(f"verbs count: {len(KNOWN_VERBS)}")
print(f"nouns count: {len(filtered_nouns)}")
print(f"please check {OUTPUT_NOUNS} and {OUTPUT_VERBS}")