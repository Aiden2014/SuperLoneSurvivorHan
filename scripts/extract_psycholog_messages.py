#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
extract content inside add psycholog,[...] from teleplay_final.csv
and save to resources/par/4/strings-summary.csv
"""

import csv
import re
import os
from pathlib import Path

def extract_psycholog_messages(input_file, output_file):
    """
    extract content inside add psycholog,[...] from the fifth column of teleplay_final.csv
    
    Args:
        input_file: input CSV file path
        output_file: output CSV file path
    """
    # Regular expression to match add psycholog,[...]
    # Need to handle possible nesting and escaping
    pattern = re.compile(r'add psycholog,\[([^\]]+)\]')
    
    messages = set()  # Use a set to remove duplicates
    
    print(f"Reading file: {input_file}")
    
    try:
        with open(input_file, 'r', encoding='utf-8') as f:
            reader = csv.reader(f)
            header = next(reader)  # Skip header row
            
            line_count = 0
            found_count = 0
            
            for row in reader:
                line_count += 1
                if len(row) >= 5:  # Ensure there is a fifth column
                    content = row[4]  # Fifth column (index 4)
                    
                    # Find all matches
                    matches = pattern.findall(content)
                    for match in matches:
                        # Remove {CR} and everything after
                        if '{CR}' in match:
                            match = match.split('{CR}')[0]
                        # Remove parentheses and everything after
                        if '(' in match:
                            match = match.split('(')[0]
                        
                        cleaned = match.strip()
                        
                        if cleaned:  # Only add non-empty messages
                            messages.add(cleaned)
                            found_count += 1
            
            print(f"Processed {line_count} lines")
            print(f"Found {found_count} psycholog messages")
            print(f"{len(messages)} unique messages after deduplication")
    
    except Exception as e:
        print(f"Error reading file: {e}")
        return
    
    # Create output directory
    output_dir = os.path.dirname(output_file)
    if output_dir:
        Path(output_dir).mkdir(parents=True, exist_ok=True)
        print(f"Created directory: {output_dir}")
    
    # Sort messages and write to output file
    sorted_messages = sorted(messages)
    
    print(f"Writing to file: {output_file}")
    try:
        with open(output_file, 'w', encoding='utf-8', newline='') as f:
            writer = csv.writer(f)
            
            # Write each message, with the same content in the first and second columns
            for message in sorted_messages:
                writer.writerow([message, message])
        
        print(f"Successfully wrote {len(sorted_messages)} records to {output_file}")
        
        # Show the first few examples
        if sorted_messages:
            print("\nFirst 10 examples:")
            for i, msg in enumerate(sorted_messages[:10], 1):
                print(f"  {i}. {msg}")
    
    except Exception as e:
        print(f"Error writing to file: {e}")
        return

def main():
    # Set file paths
    script_dir = Path(__file__).parent.parent
    input_file = script_dir / "resources" / "teleplay_final.csv"
    output_file = script_dir / "resources" / "strings-summary.csv"
    
    print("=" * 60)
    print("Extract add psycholog messages")
    print("=" * 60)
    
    if not input_file.exists():
        print(f"Error: Input file does not exist: {input_file}")
        return
    
    extract_psycholog_messages(str(input_file), str(output_file))
    
    print("=" * 60)
    print("Done!")
    print("=" * 60)

if __name__ == "__main__":
    main()
