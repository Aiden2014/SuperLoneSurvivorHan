import struct
import csv
import os

import re
import difflib

def is_valid_text(text):
    if not text: return False
    
    if len(text) < 2 or len(text) > 8000: return False
    
    key_sample = "Mittens is the greatest cat"
    
    compare_len = min(len(text), len(key_sample))
    if compare_len > 5:
        similarity = difflib.SequenceMatcher(None, text[:compare_len], key_sample[:compare_len]).ratio()
        
        if similarity > 0.4: 
            return False

    for char in text:
        if ord(char) > 127:
            return False
    
    good_chars = 0
    bad_chars = 0
    for char in text:
        code = ord(char)
        if 32 <= code <= 126 or char in '\r\n\t':
            good_chars += 1
        else:
            bad_chars += 1
            
    if bad_chars > 0 and (bad_chars / len(text) > 0.1):
        return False

    if good_chars == 0:
        return False
        
    return True

def extract_hybrid(file_path, output_csv="resources/teleplay_final.csv"):
    key = "Mittens is the greatest cat Of all time! But other top tier cats include Cotton, Mini-Me, Twig, Bhuka & Dora."
    
    with open(output_csv, "w", newline="", encoding="utf-8-sig") as csvfile:
        writer = csv.writer(csvfile)
        writer.writerow(["Section", "Offset", "Length", "Extra(ID/Addr)", "Content"])
        
        with open(file_path, "rb") as f:
            version = struct.unpack("<I", f.read(4))[0]
            count = struct.unpack("<I", f.read(4))[0]
            
            print(f"version: {version}, count: {count}")
            print(">>> Stage 1: Strictly reading index area (Index)...")
            
            first_data_offset = -1
            
            for i in range(count):
                pos = f.tell()
                
                len_bytes = f.read(4)
                if len(len_bytes) < 4: break
                length = struct.unpack("<I", len_bytes)[0]
                
                encrypted_bytes = f.read(length)
                decrypted = ""
                for j in range(length):
                    decrypted += chr(encrypted_bytes[j] ^ ord(key[j % len(key)]))
                
                padding = (4 - (length % 4)) % 4
                f.read(padding)
                
                extra_bytes = f.read(4)
                extra_val = 0
                if len(extra_bytes) == 4:
                    extra_val = struct.unpack("<I", extra_bytes)[0]
                    if first_data_offset == -1:
                        first_data_offset = extra_val
                
                clean_str = decrypted.replace('\r', '{CR}').replace('\n', '{LF}')
                writer.writerow(["INDEX", pos, length, extra_val, clean_str])

            print(f">>> Index reading completed. Current position: {f.tell()}. Data section start: {first_data_offset}")
            
            print(">>> Stage 2: Scanning data section (Data)...")
            
            if first_data_offset > f.tell():
                f.seek(first_data_offset)
            
            f.seek(0, os.SEEK_END)
            real_file_size = f.tell()
            f.seek(first_data_offset if first_data_offset != -1 else 4096)
            
            found_count = 0
            
            while f.tell() < real_file_size - 4:
                pos = f.tell()
                
                try:
                    len_val = struct.unpack("<I", f.read(4))[0]
                except:
                    break
                
                if 0 < len_val < 10000 and (pos + 4 + len_val) <= real_file_size:
                    f.seek(pos + 4)
                    
                    encrypted_bytes = f.read(len_val)
                    decrypted = ""
                    try:
                        for j in range(len_val):
                            decrypted += chr(encrypted_bytes[j] ^ ord(key[j % len(key)]))
                        
                        if is_valid_text(decrypted):
                            clean_str = decrypted.replace('\r', '{CR}').replace('\n', '{LF}')
                            writer.writerow(["DATA", pos, len_val, 0, clean_str])
                            found_count += 1
                            
                            padding = (4 - (len_val % 4)) % 4
                            f.read(padding)
                            continue 
                            
                    except Exception:
                        pass
                
                f.seek(pos + 4)

    print(f"\n✓ Extraction completed! Saved to {output_csv}")

extract_hybrid("resources\\TELEPLAY_ORIGINAL")