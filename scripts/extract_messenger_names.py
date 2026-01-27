#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
extract messenger names from the fifth column of teleplay_final.csv containing 'chrsay'
"""

import csv
import re
import os

def extract_messenger_names(input_file, output_file):
    """
    extract messenger names from teleplay_final.csv
    
    Args:
        input_file: input CSV file path
        output_file: output CSV file path
    """
    messenger_names = []
    # Match content after 'chrsay ' until ',' or '['
    chrsay_pattern = re.compile(r'chrsay\s+([^,\[]+)(?:[,\[])')
    
    # Read input file
    with open(input_file, 'r', encoding='utf-8') as f:
        reader = csv.reader(f)
        
        for row in reader:
            if len(row) >= 5:
                # The fifth column is index 4
                content = row[4]
                
                # Search for all chrsay patterns
                matches = chrsay_pattern.finditer(content)
                for match in matches:
                    messenger_name = match.group(1).strip()
                    if messenger_name and messenger_name not in messenger_names:
                        messenger_names.append(messenger_name)
    
    # Ensure output directory exists
    os.makedirs(os.path.dirname(output_file), exist_ok=True)
    
    # Write to output file (no header, two columns with the same content)
    with open(output_file, 'w', encoding='utf-8', newline='') as f:
        writer = csv.writer(f)
        
        for messenger_name in messenger_names:
            writer.writerow([messenger_name, messenger_name])
    
    print(f"Extraction complete! Found {len(messenger_names)} messenger names")
    print(f"Results saved to: {output_file}")
    
    print("\nExtracted messenger names:")
    for i, name in enumerate(messenger_names, 1):
        print(f"{i}. {name}")

if __name__ == '__main__':
    # Parent directory of the script directory
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_dir = os.path.dirname(script_dir)
    
    input_file = os.path.join(project_dir, 'resources', 'teleplay_final.csv')
    output_file = os.path.join(project_dir, 'resources', 'strings-messenger.csv')
    
    extract_messenger_names(input_file, output_file)
