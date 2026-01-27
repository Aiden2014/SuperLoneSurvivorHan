#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
extract all unique Chinese characters from specified CSV files
"""

import csv
import re
from pathlib import Path


def is_chinese_char_or_symbols(char):
    if '\u4e00' <= char <= '\u9fff':
        return True
    if '\u3000' <= char <= '\u303f':  # CJK symbols and punctuation
        return True
    if '\uff00' <= char <= '\uffef':  # Full-width characters
        return True
    if '\u2000' <= char <= '\u206f':  # General punctuation
        return True


def extract_unique_chinese_chars(csv_files, output_file):
    """
    Extract all unique Chinese characters from specified CSV files
    
    Args:
        csv_files: List of CSV file paths
        output_file: Output file path
    """
    # Use a set to store unique Chinese characters
    chinese_chars = set()

    # add "："
    chinese_chars.add("：")
    
    # Read CSV files
    for csv_file in csv_files:
        with open(csv_file, 'r', encoding='utf-8') as f:
            reader = csv.reader(f)
            
            for row in reader:
                # Iterate through each column
                for cell in row:
                    # Extract all Chinese characters in the cell
                    for char in cell:
                        if is_chinese_char_or_symbols(char):
                            chinese_chars.add(char)
    
    # Sort by Unicode order
    sorted_chars = sorted(chinese_chars)
    
    # Write to output file
    with open(output_file, 'w', encoding='utf-8') as f:
        f.write(''.join(sorted_chars))
    
    print(f"Successfully extracted {len(sorted_chars)} unique Chinese characters")
    print(f"Saved to: {output_file}")


def main():
    # Set file paths
    project_root = Path(__file__).parent.parent
    csv_files = [project_root / 'resources' / 'strings.csv',
                 project_root / 'resources' / 'strings-extra.csv',
                 project_root / 'resources' / 'strings-item.csv',
                 project_root / 'resources' / 'strings-area.csv',
                 project_root / 'resources' / 'strings-messenger.csv',
                 project_root / 'resources' / 'strings-option.csv',
                 project_root / 'resources' / 'strings-noun.csv',
                 project_root / 'resources' / 'strings-summary.csv',
                 project_root / 'resources' / 'strings-paratranz-missing.csv']
    output_file = project_root / 'resources' / 'unique_chinese_chars.txt'

    for csv_file in csv_files:
        if not csv_file.exists():
            print(f"Error: File not found {csv_file}")
            return
    
    # Extract Chinese characters
    extract_unique_chinese_chars(csv_files, output_file)

if __name__ == '__main__':
    main()
