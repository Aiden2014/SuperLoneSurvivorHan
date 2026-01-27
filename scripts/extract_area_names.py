#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
extract area names from the fifth column of teleplay_final.csv containing 'area ['
"""

import csv
import re
import os

def extract_area_names(input_file, output_file):
    """
    extract area names from teleplay_final.csv
    
    Args:
        input_file: input CSV file path
        output_file: output CSV file path
    """
    area_names = []
    area_pattern = re.compile(r'area \[(.*?)\]')
    
    # Read input file
    with open(input_file, 'r', encoding='utf-8') as f:
        reader = csv.reader(f)
        
        for row in reader:
            if len(row) >= 5:
                # The fifth column is index 4
                content = row[4]
                
                # Search for area [...] pattern
                match = area_pattern.search(content)
                if match:
                    area_name = match.group(1)
                    if area_name not in area_names:
                        area_names.append(area_name)
    
    # Ensure output directory exists
    os.makedirs(os.path.dirname(output_file), exist_ok=True)
    
    # Write to output file
    with open(output_file, 'w', encoding='utf-8', newline='') as f:
        writer = csv.writer(f)
        
        for area_name in area_names:
            writer.writerow([area_name, area_name])  # Both columns are the same area name
    
    print(f"Extraction complete! Found {len(area_names)} area names")
    print(f"Results saved to: {output_file}")
    
    print("\nExtracted area names:")
    for i, name in enumerate(area_names, 1):
        print(f"{i}. {name}")

if __name__ == '__main__':
    # Parent directory of the script directory
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_dir = os.path.dirname(script_dir)
    
    input_file = os.path.join(project_dir, 'resources', 'teleplay_final.csv')
    output_file = os.path.join(project_dir, 'resources', 'strings-area.csv')
    
    extract_area_names(input_file, output_file)
