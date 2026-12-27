<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
  xmlns:inv="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
  xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
  xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
  exclude-result-prefixes="inv cbc cac">
  <xsl:output method="html" encoding="UTF-8" omit-xml-declaration="yes" />
  <xsl:decimal-format name="tr" decimal-separator="," grouping-separator="." />
  <xsl:param name="qrImage" select="''"/>
  <xsl:param name="brandHeading" select="''"/>
  <xsl:param name="logoImage" select="''"/>
  <xsl:param name="iban" select="''"/>
  <xsl:template match="/inv:Invoice">
    <html lang="tr">
      <head>
        <meta charset="utf-8" />
        <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; img-src data:; base-uri 'none'; form-action 'none'" />
        <title>MatrahDesk Fatura <xsl:value-of select="cbc:ID"/></title>
        <style>
          @page { size: A4; margin: 14mm; }
          body { margin: 24px auto; padding: 0 20px; max-width: 790px; color: #17253b; font: 14px/1.45 Arial, sans-serif; }
          h1, h2, p { margin: 0 0 8px; } h1 { font-size: 24px; } h2 { font-size: 14px; }
          header { border-bottom: 2px solid #1c4765; padding-bottom: 14px; margin-bottom: 20px; min-height: 108px; }
          .qr { float: right; width: 108px; height: 108px; margin-left: 14px; }
          .logo { max-width: 130px; max-height: 48px; margin-bottom: 8px; }
          .muted { color: #52657b; } .parties { display: table; width: 100%; margin-bottom: 18px; }
          .party { display: table-cell; width: 50%; padding: 0 14px 0 0; }
          table { border-collapse: collapse; width: 100%; }
          th, td { border-bottom: 1px solid #d8e2eb; padding: 8px 6px; text-align: left; }
          th { background: #edf3f8; } .number { text-align: right; }
          tfoot td { font-weight: bold; } .total { background: #edf3f8; }
          .notes { margin-top: 18px; } @media print { body { margin: 0; padding: 0; } tr { break-inside: avoid; } }
        </style>
      </head>
      <body>
        <header>
          <xsl:if test="$qrImage"><img class="qr" src="{$qrImage}" alt="Fatura karekodu"/></xsl:if>
          <xsl:if test="$logoImage"><img class="logo" src="{$logoImage}" alt="Şirket logosu"/></xsl:if>
          <p class="muted">MatrahDesk · İmzasız demo</p>
          <h1>
            <xsl:choose>
              <xsl:when test="$brandHeading"><xsl:value-of select="$brandHeading"/></xsl:when>
              <xsl:when test="cbc:InvoiceTypeCode = 'IADE'">İade faturası</xsl:when>
              <xsl:when test="cbc:InvoiceTypeCode = 'TEVKIFAT'">Tevkifat faturası</xsl:when>
              <xsl:when test="cbc:InvoiceTypeCode = 'ISTISNA'">İstisna faturası</xsl:when>
              <xsl:otherwise>Satış faturası</xsl:otherwise>
            </xsl:choose>
          </h1>
          <p><strong><xsl:value-of select="cbc:ID"/></strong> · <xsl:value-of select="cbc:IssueDate"/></p>
          <p class="muted">ETTN <xsl:value-of select="cbc:UUID"/></p>
        </header>
        <div class="parties">
          <xsl:call-template name="party">
            <xsl:with-param name="title" select="'Satıcı'"/>
            <xsl:with-param name="party" select="cac:AccountingSupplierParty/cac:Party"/>
          </xsl:call-template>
          <xsl:call-template name="party">
            <xsl:with-param name="title" select="'Alıcı'"/>
            <xsl:with-param name="party" select="cac:AccountingCustomerParty/cac:Party"/>
          </xsl:call-template>
        </div>
        <table>
          <thead><tr><th>No</th><th>Mal / hizmet</th><th class="number">Miktar</th><th class="number">Birim fiyat</th><th class="number">İskonto</th><th class="number">KDV</th><th class="number">Matrah</th></tr></thead>
          <tbody>
            <xsl:for-each select="cac:InvoiceLine">
              <tr>
                <td><xsl:value-of select="cbc:ID"/></td>
                <td><xsl:value-of select="cac:Item/cbc:Name"/></td>
                <td class="number"><xsl:value-of select="cbc:InvoicedQuantity"/><xsl:text> </xsl:text><xsl:value-of select="cbc:InvoicedQuantity/@unitCode"/></td>
                <td class="number"><xsl:value-of select="format-number(cac:Price/cbc:PriceAmount, '#.##0,00##', 'tr')"/></td>
                <td class="number"><xsl:if test="cac:AllowanceCharge"><xsl:value-of select="format-number(cac:AllowanceCharge/cbc:Amount, '#.##0,00', 'tr')"/></xsl:if></td>
                <td class="number"><xsl:value-of select="format-number(cac:TaxTotal/cbc:TaxAmount, '#.##0,00', 'tr')"/></td>
                <td class="number"><xsl:value-of select="format-number(cbc:LineExtensionAmount, '#.##0,00', 'tr')"/></td>
              </tr>
            </xsl:for-each>
          </tbody>
          <tfoot>
            <tr><td colspan="6">Matrah</td><td class="number"><xsl:value-of select="format-number(cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount, '#.##0,00', 'tr')"/></td></tr>
            <tr><td colspan="6">KDV</td><td class="number"><xsl:value-of select="format-number(cac:TaxTotal/cbc:TaxAmount, '#.##0,00', 'tr')"/></td></tr>
            <xsl:if test="cac:WithholdingTaxTotal">
              <tr><td colspan="6">Tevkif edilen KDV</td><td class="number"><xsl:value-of select="format-number(cac:WithholdingTaxTotal/cbc:TaxAmount, '#.##0,00', 'tr')"/></td></tr>
            </xsl:if>
            <tr class="total"><td colspan="6">Fatura toplamı</td><td class="number"><xsl:value-of select="format-number(cac:LegalMonetaryTotal/cbc:PayableAmount, '#.##0,00', 'tr')"/><xsl:text> </xsl:text><xsl:value-of select="cbc:DocumentCurrencyCode"/></td></tr>
          </tfoot>
        </table>
        <div class="notes">
          <xsl:if test="$iban"><p>IBAN <xsl:value-of select="$iban"/></p></xsl:if>
          <xsl:if test="cac:BillingReference/cac:InvoiceDocumentReference">
            <p>Kaynak fatura <xsl:value-of select="cac:BillingReference/cac:InvoiceDocumentReference/cbc:ID"/></p>
          </xsl:if>
          <xsl:if test="cac:PaymentTerms/cbc:PaymentDueDate"><p>Vade <xsl:value-of select="cac:PaymentTerms/cbc:PaymentDueDate"/></p></xsl:if>
          <xsl:for-each select="cbc:Note[position() &gt; 1]"><p><xsl:value-of select="."/></p></xsl:for-each>
        </div>
      </body>
    </html>
  </xsl:template>
  <xsl:template name="party">
    <xsl:param name="title"/>
    <xsl:param name="party"/>
    <div class="party">
      <h2><xsl:value-of select="$title"/></h2>
      <p>
        <xsl:choose>
          <xsl:when test="$party/cac:Person"><xsl:value-of select="$party/cac:Person/cbc:FirstName"/><xsl:text> </xsl:text><xsl:value-of select="$party/cac:Person/cbc:FamilyName"/></xsl:when>
          <xsl:otherwise><xsl:value-of select="$party/cac:PartyName/cbc:Name"/></xsl:otherwise>
        </xsl:choose>
      </p>
      <p><xsl:value-of select="$party/cac:PartyIdentification/cbc:ID/@schemeID"/><xsl:text> </xsl:text><xsl:value-of select="$party/cac:PartyIdentification/cbc:ID"/></p>
      <p class="muted"><xsl:value-of select="$party/cac:PostalAddress/cbc:StreetName"/> · <xsl:value-of select="$party/cac:PostalAddress/cbc:CitySubdivisionName"/> / <xsl:value-of select="$party/cac:PostalAddress/cbc:CityName"/></p>
    </div>
  </xsl:template>
</xsl:stylesheet>
